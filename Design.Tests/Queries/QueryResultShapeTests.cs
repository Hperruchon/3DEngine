using System.Reflection;
using Design.Contracts;
using Design.Core;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;

namespace Design.Tests.Queries;

// ADR-0278 (P0.250, TASK-0618; finding E13 of the codebase review of 2026-10-04, answer Q4 A of the owner of 2026-12-20): the
// result of a query is a reference type, so a failed query gives no value, and the compiler makes each caller check Result.
public sealed class QueryResultShapeTests
{
    // Item 1: QueryResult and each method that gives one take a reference type only, so a value type as Aabb does not compile.
    [Fact]
    public void A_Query_Result_Takes_A_Reference_Type_Only()
    {
        Type[] parameters =
        [
            typeof(QueryResult<>).GetGenericArguments()[0],
            typeof(QueryBus).GetMethod(nameof(QueryBus.Query))!.GetGenericArguments()[0],
            typeof(DocumentSession).GetMethod(nameof(DocumentSession.Query))!.GetGenericArguments()[0],
        ];

        Assert.All(parameters, parameter => Assert.True(
            parameter.GenericParameterAttributes.HasFlag(GenericParameterAttributes.ReferenceTypeConstraint),
            $"The type parameter of {parameter.DeclaringMethod?.Name ?? parameter.DeclaringType!.Name} takes a value type."));
    }

    // Item 2: a failed query of a box gives no value. Until TASK-0618 Query<Aabb> gave a box of zeros with the error.
    [Fact]
    public async Task A_Failed_Query_Of_A_Box_Gives_No_Value()
    {
        var session = new DocumentSession(DesignHosting.CreateDefault(new InProcessMeshBackend()));

        var result = await session.Query<object>(new GetBoundingBoxQuery { BodyId = Guid.NewGuid() });

        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, result.Error?.Code);
        Assert.Null(result.Result);
    }
}
