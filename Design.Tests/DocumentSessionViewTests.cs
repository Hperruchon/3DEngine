using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Geometry;
using Design.Core.Hosting;

namespace Design.Tests;

// ADR-0279 (P0.251, TASK-0619; finding E19 of the codebase review of 2026-10-04, answer Q5 A of the owner of 2026-12-20): a read
// of the session gets a view of the Document that the end of the section closes, and the events without Append.
public sealed class DocumentSessionViewTests
{
    private static async Task<DocumentSession> SessionWithABox()
    {
        var session = new DocumentSession(DesignHosting.CreateDefault(new InProcessMeshBackend()));
        Assert.Equal(CommandStatus.Applied, (await session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 })).Status);
        return session;
    }

    // Items 3 and 4: each reference that leaves the section throws at its next use. Until TASK-0619 a view of Bodies that left
    // the section counted the bodies of later commands.
    [Fact]
    public async Task A_Reference_That_Leaves_The_Section_Throws_At_Its_Next_Use()
    {
        var session = await SessionWithABox();

        var (view, bodies, log, events, walk) = await session.Read((document, events) =>
        {
            var walk = document.Bodies.GetEnumerator();
            return (document, document.Bodies, document.Log, events, walk);
        });
        await session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 });

        Assert.Throws<InvalidOperationException>(() => view.Version);
        Assert.Throws<InvalidOperationException>(() => view.Bodies);
        Assert.Throws<InvalidOperationException>(() => bodies.Count);
        Assert.Throws<InvalidOperationException>(() => bodies.ToArray());
        Assert.Throws<InvalidOperationException>(() => log[0]);
        Assert.Throws<InvalidOperationException>(() => walk.MoveNext());
        Assert.Throws<InvalidOperationException>(() => events.Snapshot());
        Assert.Throws<InvalidOperationException>(() => SectionView.Live(view));

        var geometry = await session.ReadGeometry((document, _) => document);
        Assert.Throws<InvalidOperationException>(() => geometry.Bodies);
    }

    // Item 3: a value that the function copies out stays valid, as do the records, which are immutable.
    [Fact]
    public async Task A_Copy_That_The_Function_Makes_Stays_Valid()
    {
        var session = await SessionWithABox();

        var (version, bodies) = await session.Read((document, _) => (document.Version, document.Bodies.ToArray()));
        await session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 });

        Assert.Equal(1, version);
        Assert.Single(bodies);
        Assert.Equal(2, await session.Read((document, _) => document.Bodies.Count));
    }

    // Item 2: the function gets the events with no Append, so it cannot add an event to the ring.
    [Fact]
    public void A_Read_Gets_The_Events_With_No_Append()
    {
        var read = typeof(DocumentSession).GetMethod(nameof(DocumentSession.Read))!.GetParameters()[0].ParameterType;
        var arguments = read.GetGenericArguments();

        Assert.Equal(typeof(IDocumentView), arguments[0]);
        Assert.Equal(typeof(IEventLog), arguments[1]);
        Assert.Null(typeof(IEventLog).GetMethod(nameof(IEventSink.Append)));
    }

    // Item 5: a cache of the engine that has the Document as its key gives the same entry for a view of a read.
    [Fact]
    public async Task A_View_Gives_The_Cache_Entry_Of_Its_Document()
    {
        var session = await SessionWithABox();

        var (fromView, fromDocument) = await session.Read((document, _) => (FeatureList.Of(document), FeatureList.Of(SectionView.Live(document))));

        Assert.Same(fromDocument, fromView);
    }
}
