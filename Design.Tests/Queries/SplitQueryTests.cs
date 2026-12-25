using System.Reflection;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Queries;

// ADR-0276 (P0.248, TASK-0616; finding E275 of the codebase review of 2026-12-18, answer Q2 A of the owner of 2026-12-20): the
// long checks run their long part after the serial section of the session, on a copy that their first part made.
public sealed class SplitQueryTests
{
    // Items 1 and 4: the six long checks have two parts.
    public static TheoryData<Type> LongChecks => new()
    {
        typeof(CheckInterferenceQueryHandler),
        typeof(CheckWallsAndGapsQueryHandler),
        typeof(CheckFitsQueryHandler),
        typeof(GetWallRangeQueryHandler),
        typeof(CheckTravelQueryHandler),
        typeof(CheckPosesQueryHandler),
        typeof(GetInertiaQueryHandler),
    };

    [Theory]
    [MemberData(nameof(LongChecks))]
    public void Each_Long_Check_Has_Two_Parts(Type handler)
        => Assert.True(typeof(ISplitQueryHandler).IsAssignableFrom(handler), $"{handler.Name} runs whole in the serial section.");

    // Item 4: the part after the section reads no Document and no backend. The method Rest takes neither as a parameter, and no
    // closure of the handler keeps either one, so the function that Begin gives cannot read them.
    [Theory]
    [MemberData(nameof(LongChecks))]
    public void The_Part_After_The_Section_Keeps_No_Document_And_No_Backend(Type handler)
    {
        var shared = new[] { typeof(Document), typeof(IGeometryBackend), typeof(ITessellationOps), typeof(IGeometryQuery) };
        var rest = handler.GetMethod("Rest", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(rest);
        Assert.DoesNotContain(rest!.GetParameters(), parameter => shared.Contains(parameter.ParameterType));

        var closures = handler.GetNestedTypes(BindingFlags.NonPublic).Where(type => type.Name.Contains("DisplayClass", StringComparison.Ordinal)).ToList();
        Assert.All(closures, closure => Assert.DoesNotContain(
            closure.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic),
            field => shared.Contains(field.FieldType) || field.FieldType == handler));
    }

    // Items 2 and 3: a command of the person applies while the long part of a query runs, and the answer of the query has the
    // version that its first part read.
    [NativeManifoldFact]
    public async Task A_Command_Applies_While_The_Long_Part_Of_A_Query_Runs()
    {
        using var backend = new ManifoldGeometryBackend();
        var kit = DesignHosting.CreateDefault(backend);
        var slow = new SlowQueryHandler();
        kit.QueryRegistry.Register(slow);
        var session = new DocumentSession(kit);

        var query = Task.Run(() => session.Query<string>(new SlowQuery()));
        Assert.True(slow.Started.Wait(TimeSpan.FromSeconds(30)), "The long part of the query did not start.");

        var applied = await session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 }).WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal(CommandStatus.Applied, applied.Status);
        Assert.False(query.IsCompleted);

        slow.Go.Set();
        var answer = await query.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Null(answer.Error);
        Assert.Equal("long part", answer.Result);
        Assert.Equal(0, answer.AsOfDocumentVersion);
    }

    // Item 4: the pair check answers for the Document that its first part read. Two boxes of 10 overlap; a command moves one of
    // them 100 away after the first part. The long part still gives the overlap of 5 by 10 by 10 = 500, and a new query of the
    // moved body gives the pair apart.
    [NativeManifoldFact]
    public async Task The_Pair_Check_Answers_For_The_Document_That_Its_First_Part_Read()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var a = await BodyOf(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });
        var b = await BodyOf(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });
        b = await BodyOf(session, new TranslateCommand { BodyId = b, Dx = 5, Dy = 0, Dz = 0 });
        var query = new CheckInterferenceQuery { BodyIds = $"{a},{b}" };

        var rest = await session.ReadGeometry((document, geometry) => new CheckInterferenceQueryHandler().Begin(query, SectionView.Live(document), geometry, CancellationToken.None));
        var c = await BodyOf(session, new TranslateCommand { BodyId = b, Dx = 100, Dy = 0, Dz = 0 });

        var before = Assert.IsType<InterferenceInfo>(rest(CancellationToken.None).Result);
        Assert.Equal(PairClass.Overlapping, Assert.Single(before.Pairs).Class);
        Assert.Equal(500, Assert.Single(before.Pairs).Volume);

        var after = await session.Query<InterferenceInfo>(new CheckInterferenceQuery { BodyIds = $"{a},{c}" });
        Assert.Equal(PairClass.Apart, Assert.Single(after.Result!.Pairs).Class);
    }

    private static async Task<Guid> BodyOf(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>("bodyId", out var id) ? id : Guid.Empty;
    }

    private sealed record SlowQuery : Query
    {
        public override string Name => "TestSlowQuery";

        public override int SchemaVersion => 1;
    }

    // A query whose long part waits until the test lets it go.
    private sealed class SlowQueryHandler : IQueryHandler, ISplitQueryHandler
    {
        public ManualResetEventSlim Started { get; } = new();

        public ManualResetEventSlim Go { get; } = new();

        public string QueryName => "TestSlowQuery";

        public int SchemaVersion => 1;

        public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

        public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>();

        public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
            => SplitQuery.Whole(this, query, document, backend, ct);

        public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
            => token =>
            {
                Started.Set();
                Go.Wait(token);
                return QueryHandlerResult.Success("long part");
            };

        public Query Create(QueryInput input) => new SlowQuery();
    }
}
