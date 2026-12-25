using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace Design.Tests.Diagnostics;

// Finding T143 of the codebase review of 2026-12-13 (TASK-0633, answer 5 B of the owner of 2026-12-20): the compiled meaning of
// each value that becomes the code of a diagnostic. The scanner of parts of codes reads constants, and a code built at run time
// from a part with no constant form passed it: an enumeration, a cast of a number to a char, a switch on a char. This walk starts
// at each property or field of type string whose name ends in Code (Code, FailedCode, ConsumedCode) in the sources, and goes back through each value that the compiler sends to it:
// an argument to its parameter, an assignment or an initializer to its variable, a return to its method, a branch of a
// conditional, a switch or a ??. Each value at the end of the walk must be a constant that is a whole code. Any other value, as
// a concatenation, an interpolation, a call of a method outside the sources or a cast, is a code that the program builds, and
// the gate names it.
internal static class CodeFlow
{
    // A value that is not a whole code, with its file, its line and its text.
    internal sealed record Finding(string Path, int Line, string Text, string Reason);

    // The findings of the files, and the count of the values that the walk read.
    public static (IReadOnlyList<Finding> Findings, int Values) Check(IReadOnlyList<SemanticModel> models, Func<string, bool> isCode)
    {
        ArgumentNullException.ThrowIfNull(models);
        ArgumentNullException.ThrowIfNull(isCode);
        var flows = new Dictionary<string, List<IOperation>>(StringComparer.Ordinal);
        var roots = new SortedSet<string>(StringComparer.Ordinal);
        var records = new Dictionary<string, string>(StringComparer.Ordinal);
        var gate = new object();
        Parallel.ForEach(models, model =>
        {
            var local = new List<(string Key, IOperation Value)>();
            var localRoots = new List<string>();
            var localRecords = new List<(string Property, string Parameter)>();
            var root = model.SyntaxTree.GetRoot();
            foreach (var node in root.DescendantNodes())
            {
                if (model.GetDeclaredSymbol(node) is { } declared && declared is IPropertySymbol or IFieldSymbol)
                {
                    var type = declared is IPropertySymbol p ? p.Type : ((IFieldSymbol)declared).Type;
                    if (declared.Name.EndsWith("Code", StringComparison.Ordinal) && type.SpecialType == SpecialType.System_String)
                        localRoots.Add(Key(declared));
                }

                if (model.GetDeclaredSymbol(node) is IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } constructor } parameter
                    && constructor.ContainingType.IsRecord
                    && constructor.ContainingType.GetMembers(parameter.Name).OfType<IPropertySymbol>().FirstOrDefault() is { } positional)
                {
                    localRecords.Add((Key(positional), Key(parameter)));
                    if (positional.Name.EndsWith("Code", StringComparison.Ordinal) && positional.Type.SpecialType == SpecialType.System_String)
                        localRoots.Add(Key(positional));
                }

                var operation = model.GetOperation(node);
                switch (operation)
                {
                    case IArgumentOperation { Parameter: { } target, ArgumentKind: not ArgumentKind.DefaultValue } argument:
                        local.Add((Key(target), argument.Value));
                        break;
                    case ISimpleAssignmentOperation assignment when Target(assignment.Target) is { } target:
                        local.Add((Key(target), assignment.Value));
                        break;
                    case IVariableDeclaratorOperation { Initializer: { } initializer } declarator:
                        local.Add((Key(declarator.Symbol), initializer.Value));
                        break;
                    case IPropertyInitializerOperation propertyInitializer:
                        foreach (var property in propertyInitializer.InitializedProperties)
                            local.Add((Key(property), propertyInitializer.Value));
                        break;
                    case IFieldInitializerOperation fieldInitializer:
                        foreach (var field in fieldInitializer.InitializedFields)
                            local.Add((Key(field), fieldInitializer.Value));
                        break;
                    case IReturnOperation { ReturnedValue: { } returned } when Owner(model, node) is { } owner:
                        local.Add((Key(owner) + "#return", returned));
                        break;
                    case IMethodBodyOperation or IBlockOperation:
                        break;
                }
            }

            lock (gate)
            {
                foreach (var (key, value) in local)
                {
                    if (!flows.TryGetValue(key, out var list))
                        flows[key] = list = [];
                    list.Add(value);
                }

                roots.UnionWith(localRoots);
                foreach (var (property, parameter) in localRecords)
                    records[property] = parameter;
            }
        });

        var findings = new List<Finding>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var queue = new Queue<string>(roots);
        var values = 0;
        void Enqueue(string key)
        {
            if (seen.Add(key))
                queue.Enqueue(key);
        }

        foreach (var key in roots)
            seen.Add(key);
        while (queue.Count > 0)
        {
            var key = queue.Dequeue();
            if (records.TryGetValue(key, out var parameter))
                Enqueue(parameter);
            if (!flows.TryGetValue(key, out var list))
                continue;
            foreach (var value in list)
            {
                values++;
                Classify(value, isCode, Enqueue, findings);
            }
        }

        return ([.. findings.Distinct().OrderBy(f => f.Path, StringComparer.Ordinal).ThenBy(f => f.Line)], values);
    }

    private static void Classify(IOperation value, Func<string, bool> isCode, Action<string> enqueue, List<Finding> findings)
    {
        while (value is IConversionOperation { IsImplicit: true } or IParenthesizedOperation)
            value = value is IConversionOperation conversion ? conversion.Operand : ((IParenthesizedOperation)value).Operand;

        if (value.ConstantValue is { HasValue: true } constant)
        {
            if (constant.Value is null || (constant.Value is string text && isCode(text)))
                return;
            findings.Add(Found(value, "a constant that is not a whole code"));
            return;
        }

        switch (value)
        {
            case IParameterReferenceOperation reference:
                enqueue(Key(reference.Parameter));
                return;
            case ILocalReferenceOperation reference:
                enqueue(Key(reference.Local));
                return;
            case IFieldReferenceOperation { Field.Locations: [{ IsInSource: true }, ..] } reference:
                enqueue(Key(reference.Field));
                return;
            case IPropertyReferenceOperation { Property.Locations: [{ IsInSource: true }, ..] } reference:
                enqueue(Key(reference.Property));
                return;
            case IInvocationOperation { TargetMethod.Locations: [{ IsInSource: true }, ..] } invocation:
                enqueue(Key(invocation.TargetMethod) + "#return");
                return;
            case IConditionalOperation conditional:
                Classify(conditional.WhenTrue, isCode, enqueue, findings);
                if (conditional.WhenFalse is { } whenFalse)
                    Classify(whenFalse, isCode, enqueue, findings);
                return;
            case IConditionalAccessOperation access:
                Classify(access.WhenNotNull, isCode, enqueue, findings);
                return;
            case ICoalesceOperation coalesce:
                Classify(coalesce.Value, isCode, enqueue, findings);
                Classify(coalesce.WhenNull, isCode, enqueue, findings);
                return;
            case ISwitchExpressionOperation switchExpression:
                foreach (var arm in switchExpression.Arms)
                    Classify(arm.Value, isCode, enqueue, findings);
                return;
            default:
                findings.Add(Found(value, "a value that the program builds"));
                return;
        }
    }

    private static Finding Found(IOperation value, string reason)
    {
        var span = value.Syntax.GetLocation().GetLineSpan();
        return new Finding(span.Path, span.StartLinePosition.Line + 1, value.Syntax.ToString(), reason);
    }

    private static ISymbol? Target(IOperation target) => target switch
    {
        IFieldReferenceOperation field => field.Field,
        IPropertyReferenceOperation property => property.Property,
        ILocalReferenceOperation local => local.Local,
        IParameterReferenceOperation parameter => parameter.Parameter,
        _ => null,
    };

    // The method, the local function or the lambda that holds a return, or null.
    private static ISymbol? Owner(SemanticModel model, SyntaxNode node)
        => node.Ancestors().Select(ancestor => model.GetDeclaredSymbol(ancestor) ?? model.GetSymbolInfo(ancestor).Symbol)
            .FirstOrDefault(symbol => symbol is IMethodSymbol);

    // One key for a symbol in each compilation: the member by its documentation identifier, a parameter by its method and place,
    // and a local by its file and place.
    internal static string Key(ISymbol symbol) => symbol switch
    {
        IParameterSymbol parameter => Key(parameter.ContainingSymbol) + "#" + parameter.Ordinal.ToString(System.Globalization.CultureInfo.InvariantCulture),
        ILocalSymbol local => "L:" + local.Locations[0].GetLineSpan().Path + ":" + local.Locations[0].SourceSpan.Start.ToString(System.Globalization.CultureInfo.InvariantCulture),
        IMethodSymbol { MethodKind: MethodKind.LocalFunction or MethodKind.AnonymousFunction } method
            => "F:" + method.Locations[0].GetLineSpan().Path + ":" + method.Locations[0].SourceSpan.Start.ToString(System.Globalization.CultureInfo.InvariantCulture),
        _ => symbol.OriginalDefinition.GetDocumentationCommentId() ?? symbol.ToDisplayString(),
    };
}
