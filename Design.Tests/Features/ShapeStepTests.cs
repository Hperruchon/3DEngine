using System.Reflection;
using Design.Core.ShapeSteps;
using Design.Tests.Governance;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Design.Tests.Features;

// The gate of ADR-0602 (row P0.288, TASK-1203): a step that makes a shape has one place, its class in Design.Core/ShapeSteps/.
//
// 1. No file outside the folder asks for the type of a step: no pattern, cast, "as", typeof, OfType or Cast with the command of a step, no
//    comparison with the name of its command in the engine, and no class of a step by its name. The handler of a command can cast to it.
// 2. Each part of a step is abstract, so a class with a missing part does not compile. A class between ShapeStep and a step can give a part
//    for its family, and then no step can change it.
// 3. Each class of a step, and each command whose handler makes a body, has its line in ShapeStepList.
public class ShapeStepTests
{
    private const string Folder = "Design.Core/ShapeSteps/";

    private static readonly string[] Projects = [.. Directory.EnumerateDirectories(RepositoryFiles.Path())
        .Select(path => Path.GetFileName(path)!)
        .Where(name => (name.StartsWith("Design.", StringComparison.Ordinal) || name.StartsWith("Client.", StringComparison.Ordinal)) && !name.EndsWith("Tests", StringComparison.Ordinal))
        .Order(StringComparer.Ordinal), "eng"];

    private static readonly HashSet<string> Commands = [.. ShapeStepList.All.Select(line => line.Command.Name)];

    // The names of the classes of the folder that make a step or a family of steps.
    private static readonly HashSet<string> StepClasses = [.. typeof(ShapeStep).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(ShapeStep))).Select(type => type.Name)];

    [Fact]
    public void No_File_Outside_The_Folder_Asks_For_The_Type_Of_A_Step()
    {
        var sources = WindowTextGateTests.Sources(Projects).Where(file => !file.Path.Contains("/bin/", StringComparison.Ordinal) && !file.Path.Contains("/obj/", StringComparison.Ordinal)).ToList();
        Assert.Contains(sources, file => file.Path == "Design.Core/Features/KernelProjection.cs");
        Assert.Contains(sources, file => file.Path == Folder + "BoxStep.cs");
        var asks = sources.Where(file => !file.Path.StartsWith(Folder, StringComparison.Ordinal)).SelectMany(file => Asks(file.Path, file.Text)).ToList();
        Assert.True(asks.Count == 0,
            "ADR-0602: only Design.Core/ShapeSteps/ knows the type of a step. Give the answer as a part of ShapeStep, and ask ShapeStepList.Of.\n  " + string.Join("\n  ", asks));
    }

    [Theory]
    [InlineData("bool F(object c) => c is ExtrudeCommand;", true)]
    [InlineData("bool F(object c) => c is not Design.Core.Commands.ExtrudeCommand;", true)]
    [InlineData("bool F(object c) => c is TranslateCommand or RotateCommand;", true)]
    [InlineData("bool F(object c) => c is HoleCommand { Depth: null };", true)]
    [InlineData("int F(object c) => c switch { CreateBoxCommand box => 1, _ => 0 };", true)]
    [InlineData("void F(object c) { switch (c) { case UnionCommand: break; } }", true)]
    [InlineData("void F(object c) { switch (c) { case UnionCommand union when true: break; } }", true)]
    [InlineData("object F(object c) => (c as AddInstanceCommand)?.SourceId;", true)]
    [InlineData("object F(object c) => (SubtractCommand)c;", true)]
    [InlineData("bool F(object c) => c.GetType() == typeof(CreateConeCommand);", true)]
    [InlineData("object F(object[] c) => c.OfType<ExtrudeCommand>();", true)]
    [InlineData("bool F(Command c) => c.Name == \"CreateBox\";", true)]
    [InlineData("int F(Command c) => c.Name switch { \"Hole\" => 1, _ => 0 };", true)]
    [InlineData("bool F(object c) => c is ExtrudeStep;", true)]
    [InlineData("object F(object c) => (ExtrudeCommand?)c;", true)]
    [InlineData("bool F(Command c) => c.Name.Equals(\"Hole\");", true)]
    [InlineData("object F() => new ExtrudeCommand { Distance = 1 };", false)]
    [InlineData("double F(ExtrudeCommand extrude) => extrude.Distance;", false)]
    [InlineData("bool F(AddPatternCommand p) => p.Kind is not (AddPatternCommand.Linear or AddPatternCommand.Grid);", false)]
    [InlineData("bool F(object c) => c is PlaceBodyCommand;", false)]
    public void The_Scan_Finds_Each_Question(string member, bool found)
        => Assert.Equal(found, Asks("Design.Core/X.cs", $"class X {{ {member} }}").Count > 0);

    [Fact]
    public void The_Handler_Of_A_Command_Can_Cast_To_It()
    {
        Assert.NotEmpty(Asks("Design.Core/X.cs", "using Cut = Design.Core.Commands.HoleCommand; class X { }"));
        Assert.Empty(Asks("Design.Core/X.cs", "class HoleCommandHandler { object F(object c) => (HoleCommand)c; }"));
        Assert.NotEmpty(Asks("Design.Core/X.cs", "class HoleCommandHandler { object F(object c) => (UnionCommand)c; }"));
    }

    private static List<string> Asks(string path, string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source);
        var names = ShapeStepList.All.Select(line => line.Command.Name[..^"Command".Length]).ToHashSet();
        var engine = path.StartsWith("Design.", StringComparison.Ordinal);
        var asks = new List<string>();
        foreach (var token in tree.GetRoot().DescendantTokens())
        {
            var asked = token.Kind() switch
            {
                SyntaxKind.IdentifierToken when StepClasses.Contains(token.ValueText) => true,
                SyntaxKind.IdentifierToken when Commands.Contains(token.ValueText) => AsksType(token),
                SyntaxKind.StringLiteralToken when engine && names.Contains(token.ValueText) => Compared(token.Parent!),
                _ => false,
            };
            if (asked)
                asks.Add($"{path}:{tree.GetLineSpan(token.Span).StartLinePosition.Line + 1}: {token.ValueText}");
        }

        return asks;
    }

    private static bool AsksType(SyntaxToken token)
    {
        if (token.Parent is not SimpleNameSyntax name)
            return false;
        // The whole name of the type: Design.Core.Commands.HoleCommand. A name before a point is a constant of the command, as
        // AddPatternCommand.Linear.
        ExpressionSyntax whole = name;
        while (whole.Parent is QualifiedNameSyntax or MemberAccessExpressionSyntax or AliasQualifiedNameSyntax)
        {
            var last = whole.Parent is QualifiedNameSyntax qualified ? qualified.Right : whole.Parent is MemberAccessExpressionSyntax access ? access.Name : ((AliasQualifiedNameSyntax)whole.Parent).Name;
            if (last != whole && !last.Contains(name))
                return false;
            whole = (ExpressionSyntax)whole.Parent;
        }

        var asks = (whole.Parent is NullableTypeSyntax nullable ? nullable.Parent : whole.Parent) switch
        {
            // Another name for the command hides each later question.
            UsingDirectiveSyntax => true,
            PatternSyntax or CaseSwitchLabelSyntax or CastExpressionSyntax or TypeOfExpressionSyntax => true,
            BinaryExpressionSyntax binary => binary.IsKind(SyntaxKind.IsExpression) || binary.IsKind(SyntaxKind.AsExpression),
            TypeArgumentListSyntax { Parent: GenericNameSyntax { Identifier.ValueText: "OfType" or "Cast" } } => true,
            _ => false,
        };
        return asks && token.Parent.Ancestors().OfType<TypeDeclarationSyntax>().All(type => type.Identifier.ValueText != token.ValueText + "Handler");
    }

    private static bool Compared(SyntaxNode literal)
        => literal.Parent is ConstantPatternSyntax or CaseSwitchLabelSyntax
            || literal.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Equals" } } }
            || (literal.Parent is BinaryExpressionSyntax binary && (binary.IsKind(SyntaxKind.EqualsExpression) || binary.IsKind(SyntaxKind.NotEqualsExpression)));

    [Fact]
    public void Each_Part_Of_A_Step_Is_Required() => Assert.Empty(Optional([typeof(ShapeStep), .. typeof(ShapeStep).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(ShapeStep)))]));

    [Fact]
    public void A_Part_With_A_Silent_Answer_Is_Found()
    {
        var optional = Optional([typeof(WithDefault), typeof(Family)]);
        Assert.Equal([$"WithDefault.{nameof(WithDefault.Answer)}", "Family.ToString"], optional);
        Assert.DoesNotContain(optional, part => part.EndsWith(nameof(WithDefault.Required), StringComparison.Ordinal));
    }

    // The parts that a new step can forget with no compile error: a virtual member with a body, and a part of a family that a step can change.
    private static List<string> Optional(IEnumerable<Type> types)
        => [.. types.Where(type => type.IsAbstract)
            .SelectMany(type => type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(method => method is { IsVirtual: true, IsAbstract: false, IsFinal: false })
                .Select(method => $"{type.Name}.{method.Name}"))];

    private abstract class WithDefault
    {
        public virtual int Answer() => 0;

        public abstract int Required();
    }

    private abstract class Family : WithDefault
    {
        public sealed override int Required() => 1;

        public override string ToString() => "";
    }

    [Fact]
    public void Each_Step_Has_Its_Line()
    {
        // A RemovedStep and a FreedStep have no command in the log, so they have no line (ADR-0609 item 3, ADR-0879). The line of MirrorBody makes a second class for its second mode.
        List<(ShapeStep First, ShapeStepList.Line Second)> pairs = [.. ShapeStepList.All.Select(line => (line.Make((Design.Contracts.Command)Activator.CreateInstance(line.Command)!), line)),
            .. ShapeStepList.All.Where(line => line.Command == typeof(Design.Core.Commands.MirrorBodyCommand)).Select(line => (line.Make(new Design.Core.Commands.MirrorBodyCommand { BodyId = Guid.Empty, Mode = Design.Core.Commands.MirrorBodyCommand.Joined }), line))];
        Assert.Equal(typeof(ShapeStep).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(ShapeStep)) && !type.IsAbstract && type != typeof(RemovedStep) && type != typeof(FreedStep)).Select(type => type.Name).Order(), pairs.Select(pair => pair.First.GetType().Name).Order());
        Assert.All(pairs, pair => Assert.IsType(pair.Second.Command, pair.First.Command));

        // A step whose size a command changes names this command in its line, and its class answers with the new size and the names of the sizes or of the choices.
        Assert.All(pairs, pair =>
        {
            Assert.Equal(pair.Second.SizeCommand is not null, (pair.First.Sizes ?? pair.First.Choices ?? (object?)pair.First.Hole) is not null);
            Assert.Equal(pair.First.Chain == ChainPart.Moves, pair.First.Move is not null);
        });

        var makers = Makers(WindowTextGateTests.Sources(["Design.Core"]).Select(file => file.Text));
        Assert.Equal(Commands.Order(), makers.Order());
    }

    [Theory]
    [InlineData("class ChamferCommandHandler { object F() => CommandHandlerResult.Success(outputs, createdBodies: [body]); }", "ChamferCommand")]
    [InlineData("class ChamferCommandHandler { object F() => CommandHandlerResult.Success(outputs, [new BodyRecord(handle, \"Solid\")]); }", "ChamferCommand")]
    [InlineData("class ChamferCommandHandler { object F() => EdgeWork.Handle(document); } class EdgeWork { object Handle() => Body(); object Body() => new BodyRecord(handle, \"Solid\"); }", "ChamferCommand")]
    [InlineData("class ChamferCommandHandler { object F() => Outer.Handle(); } class Outer { object Handle() => Inner.Make(); } class Inner { object Make() => new BodyRecord(handle, \"Solid\"); }", "ChamferCommand")]
    [InlineData("class ChamferCommandHandler { object F() => CommandHandlerResult.Success(outputs, changedBodies: [body]); }", null)]
    public void A_Command_That_Makes_A_Body_Is_Found(string source, string? command) => Assert.Equal(command is null ? [] : [command], Makers([source]));

    // The command of each handler that makes a body, itself or through a class that is not a handler.
    private static List<string> Makers(IEnumerable<string> sources)
    {
        const string Handler = "CommandHandler";
        var types = sources.SelectMany(source => CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
            .Select(type => (Name: type.Identifier.ValueText, Makes: type.DescendantNodes().Any(MakesBody), Uses: type.DescendantTokens().Where(token => token.IsKind(SyntaxKind.IdentifierToken)).Select(token => token.ValueText).ToHashSet()))
            .ToList();
        var makers = types.Where(type => type.Makes).Select(type => type.Name).ToHashSet();
        while (types.Where(type => !makers.Contains(type.Name) && type.Uses.Any(name => makers.Contains(name) && !name.EndsWith(Handler, StringComparison.Ordinal))).Select(type => type.Name).ToList() is { Count: > 0 } more)
            makers.UnionWith(more);
        return [.. makers.Where(name => name.EndsWith(Handler, StringComparison.Ordinal)).Select(name => name[..^"Handler".Length])];
    }

    private static bool MakesBody(SyntaxNode node) => node is NameColonSyntax { Name.Identifier.ValueText: "createdBodies" }
        or ObjectCreationExpressionSyntax { Type: IdentifierNameSyntax { Identifier.ValueText: "BodyRecord" } };
}
