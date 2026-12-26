using System.Buffers.Binary;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Queries;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Making;

// ADR-0817 (row B7.6, TASK-1647): the files to make the parts, with the cases M7-17, M7-18, M7-19, M7-21, M7-26 and the second part of M7-27.
public sealed class MakingFilesTests
{
    private static async Task<MadeFiles> Files(PlantedObjects objects, string? project = "Lampe", string language = "fr")
        => (await objects.Session.ReadGeometry((view, backend) => MakingFiles.Begin(view, backend, project, language, default)))(default);

    private static async Task<Guid> Named(PlantedObjects objects, Guid body, string name)
    {
        await Do(objects, new RenameBodyCommand { BodyId = body, NewName = name });
        return body;
    }

    private static List<(string Name, string Property)> Answers(string id)
        => [.. JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Making", "Cases", id + ".json")).RootElement.GetProperty("answers").EnumerateArray()
            .Select(answer => (answer.GetProperty("name").GetString()!, answer.GetProperty("property").GetString()!))];

    private static async Task Do(PlantedObjects objects, Command command)
    {
        var result = await objects.Session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
    }

    private static string Sheet(MadeFiles files) => Encoding.UTF8.GetString(Assert.Single(files.Files, file => file.Name.EndsWith(".txt", StringComparison.Ordinal)).Content);

    // The signed volume, the box and the header of a binary STL file, read from its bytes only.
    private static (double Volume, float[] Low, float[] High, string Header) Read(byte[] stl)
    {
        var count = (int)BinaryPrimitives.ReadUInt32LittleEndian(stl.AsSpan(80));
        Assert.Equal(84 + (50 * count), stl.Length);
        var (volume, low, high) = (0.0, new[] { float.MaxValue, float.MaxValue, float.MaxValue }, new[] { float.MinValue, float.MinValue, float.MinValue });
        for (var t = 0; t < count; t++)
        {
            var p = Enumerable.Range(0, 9).Select(i => BinaryPrimitives.ReadSingleLittleEndian(stl.AsSpan(84 + (50 * t) + 12 + (4 * i)))).ToArray();
            for (var i = 0; i < 9; i++)
                (low[i % 3], high[i % 3]) = (Math.Min(low[i % 3], p[i]), Math.Max(high[i % 3], p[i]));
            volume += ((p[0] * (((double)p[4] * p[8]) - ((double)p[5] * p[7]))) + (p[1] * (((double)p[5] * p[6]) - ((double)p[3] * p[8]))) + (p[2] * (((double)p[3] * p[7]) - ((double)p[4] * p[6])))) / 6;
        }

        return (volume, low, high, Encoding.ASCII.GetString(stl, 0, 80));
    }

    private static byte[] Stl(MadeFiles files, Guid body)
        => files.Files.Single(file => file.Name == files.Pieces.Single(piece => piece.Bodies.Contains(body)).Stl).Content;

    [NativeManifoldFact]
    public async Task The_Names_Of_M7_17_Stay_In_The_Folder()
    {
        using var objects = new PlantedObjects();
        var answers = Answers("M7-17").Where(answer => !answer.Name.Contains(':', StringComparison.Ordinal)).ToList();
        Assert.Equal("Pied and Pied-2", answers[^1].Property);
        (string, string?)[] names = [.. answers.SkipLast(1).Select(answer => (answer.Name, (string?)answer.Property)), ("Pied", "Pied"), ("Pied", "Pied-2"), ("Boi\u0302te", "Boite-2"), (new string('a', 128), null)];
        for (var i = 0; i < names.Length; i++)
            await Named(objects, await objects.Block(20 * i, (20 * i) + 10 + i, 0, 10, 0, 10), names[i].Item1);

        var version = await objects.Session.Read((document, _) => document.Version);
        var files = await Files(objects, "../Lampe d'été");
        Assert.Equal($"---Lampe d-ete_v{version}", files.Folder);
        Assert.Equal([.. names[..8].Select(name => $"---Lampe d-ete_{name.Item2}_v{version}.stl")], files.Pieces.Take(8).Select(piece => piece.Stl));
        Assert.Equal(files.Files.Count, files.Files.Select(file => file.Name.ToUpperInvariant()).Distinct().Count());
        Assert.All(files.Files, file => Assert.True(file.Name.Length <= 100 && file.Name.All(c => char.IsAsciiLetterOrDigit(c) || c is ' ' or '-' or '_' or '.')));
        Assert.Equal(19, files.Files.Count);
        Assert.Equal("ProjetXpieceX".Length, MakingFiles.SimpleName("ProjetXpieceX", "").Length);
        Assert.Equal("piece", MakingFiles.SimpleName("  ", "piece"));
    }

    // Each letter of Latin-1 has the plain letter that a second table gives, the one of Unicode.
    [Fact]
    public void Each_Letter_With_An_Accent_Gives_Its_Plain_Letter()
    {
        for (var letter = 'À'; letter <= 'ÿ'; letter++)
            if (letter.ToString().Normalize(NormalizationForm.FormD) is { Length: > 1 } parts)
                Assert.Equal("a" + parts[0], MakingFiles.SimpleName("a" + letter, ""));
    }

    // Case M7-21, and the same for each face of the box: the lowest point is at 0, the volume keeps its sign.
    [NativeManifoldFact]
    public async Task The_Box_Of_M7_21_Lies_On_Its_Face()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Block(5, 15, -20, 0, 7, 37);
        foreach (var (down, size) in new[] { ((0, 1, 0), new[] { 10f, 30, 20 }), ((0, -1, 0), [10, 30, 20]), ((1, 0, 0), [30, 20, 10]), ((-1, 0, 0), [30, 20, 10]), ((0, 0, 1), [10, 20, 30]), ((0, 0, -1), [10, 20, 30]) })
        {
            await Do(objects, new SetBodyProcessCommand { BodyId = box, DownX = down.Item1, DownY = down.Item2, DownZ = down.Item3 });
            var (volume, low, high, _) = Read(Stl(await Files(objects), box));
            Assert.Equal([0, 0, 0], low);
            Assert.Equal(size, high);
            Assert.Equal(6000, volume, 1e-9);
        }

        // A direction that follows no axis: a part that stands on a face of a slope keeps its volume, and one whole face is at 0.
        await Do(objects, new SetBodyProcessCommand { BodyId = box, DownX = 1, DownY = 2, DownZ = 2 });
        var slant = Read(Stl(await Files(objects), box));
        Assert.Equal((6000, 0), (Math.Round(slant.Volume, 2), slant.Low[2]));
        Assert.Equal(((10 * 1) + (20 * 2) + (30 * 2)) / 3.0, slant.High[2], 1e-4);
    }

    [NativeManifoldFact]
    public async Task A_New_Name_Keeps_The_File_Of_M7_18_And_A_New_Size_Does_Not()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Block(0, 10, 0, 10, 0, 10);
        var other = await objects.Made(new CreateBoxCommand { SizeX = 5, SizeY = 6, SizeZ = 7 });
        MadePiece Of(MadeFiles files) => files.Pieces.Single(piece => piece.Bodies.Contains(other));
        var first = Of(await Files(objects));

        await Named(objects, other, "Pied");
        var named = await Files(objects);
        Assert.Equal((first.Shape, first.Values, first.Hash), (Of(named).Shape, Of(named).Values, Of(named).Hash));
        var header = Read(Stl(named, other)).Header;
        Assert.StartsWith(StlExport.Header + "; v", header, StringComparison.Ordinal);
        Assert.EndsWith($"; {first.Hash![..8]}", header.TrimEnd(' '), StringComparison.Ordinal);

        await Do(objects, new SetBoxSizeCommand { BoxId = other, SizeX = 5, SizeY = 6, SizeZ = 8 });
        Assert.NotEqual(first.Hash, Of(await Files(objects)).Hash);
        await Do(objects, new UndoCommand());
        Assert.Equal(first.Hash, Of(await Files(objects)).Hash);
        Assert.NotEqual(box, other);
    }

    // Case M7-19: a refused part keeps its files, and one open mesh does not stop the four good parts.
    [NativeManifoldFact]
    public async Task A_Refused_Part_And_An_Open_Mesh_Of_M7_19()
    {
        using var objects = new PlantedObjects();
        var thin = await Named(objects, await objects.Block(0, 40, 0, 40, 0, 0.5), "Mince");
        var good = new List<Guid>();
        for (var i = 1; i <= 4; i++)
            good.Add(await objects.Block(60 * i, (60 * i) + 20 + i, 0, 20, 0, 20));
        var print = await CheckMakingTests.Own(objects, CheckMakingTests.Value("minWall", "1.2"));
        foreach (var body in good.Append(thin))
            await CheckMakingTests.Way(objects, body, print, (0, 0, -1));
        var open = await Named(objects, await objects.MeshCube(0, 100, 0, 10), "Ouverte");
        objects.Lose(open);

        var files = await Files(objects);
        var refused = files.Pieces.Single(piece => piece.Bodies.Contains(thin));
        Assert.True(refused.Refused);
        Assert.EndsWith(MakingFiles.RefusedMark + ".stl", refused.Stl, StringComparison.Ordinal);
        Assert.Equal(4, files.Pieces.Count(piece => piece.Stl is not null && !piece.Bodies.Contains(thin)));
        Assert.Equal(5, files.Files.Count(file => file.Name.EndsWith(".stl", StringComparison.Ordinal)));
        Assert.Single(files.Pieces, piece => piece.Error is not null && piece.Bodies.Contains(open));
        Assert.Contains("REFUSÉ", Sheet(files), StringComparison.Ordinal);
        Assert.Contains("un mur est trop mince", Sheet(files), StringComparison.Ordinal);
        Assert.Contains("Pas de fichier STL", Sheet(files), StringComparison.Ordinal);
    }

    // Case M7-26: the hole of a part is a cylinder in its STEP file.
    [NativeManifoldFact]
    public async Task The_Hole_Of_M7_26_Is_A_Cylinder_In_The_Step_File()
    {
        using var objects = new PlantedObjects();
        var plate = await objects.Made(new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 5 });
        var drilled = await objects.Made(new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 2.5, Diameter = 4 });
        var files = await Files(objects);
        var step = Encoding.ASCII.GetString(files.Files.Single(file => file.Name == files.Pieces.Single(piece => piece.Bodies.Contains(drilled)).Step).Content);
        Assert.Contains("CYLINDRICAL_SURFACE", step, StringComparison.Ordinal);
    }

    // The second part of M7-27: two instances are one file, and a mirrored copy has its own.
    [NativeManifoldFact]
    public async Task A_Mirrored_Copy_Of_M7_27_Has_Its_Own_File()
    {
        using var objects = new PlantedObjects();
        var foot = await Named(objects, await objects.Profile(5, (0, 0), (30, 0), (30, 10), (10, 10), (10, 20), (0, 20)), "Pied");
        var mirrored = await objects.Made(new MirrorBodyCommand { BodyId = foot, Mode = MirrorBodyCommand.NewPart, Plane = "yz" });
        var files = await Files(objects);
        Assert.Equal(2, files.Pieces.Count);
        Assert.DoesNotContain("à faire 2 fois", Sheet(files), StringComparison.Ordinal);
        Assert.NotEqual(Stl(files, foot), Stl(files, mirrored));
        Assert.Equal(Read(Stl(files, foot)).Volume, Read(Stl(files, mirrored)).Volume, 1e-3);

        var same = await objects.Made(new AddInstanceCommand { SourceId = foot, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 100, Dz = 0 });
        files = await Files(objects);
        Assert.Equal(2, files.Pieces.Count);
        Assert.Equal([foot, same], files.Pieces[0].Bodies);
        Assert.Contains("à faire 2 fois", Sheet(files), StringComparison.Ordinal);
    }

    // Each STL is read again and has the volume of its part, and no missing line says "good".
    [NativeManifoldFact]
    public async Task Each_File_Has_The_Volume_Of_Its_Part_And_The_Sheet_Says_What_Is_Not_Verified()
    {
        using var objects = new PlantedObjects();
        var box = await Named(objects, await objects.Box1(), "Boîte");
        var lid = await Named(objects, await objects.Lid1(62.87), "Couvercle");
        var files = await Files(objects);
        foreach (var body in new[] { box, lid })
        {
            var volume = (await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = body })).Volume;
            Assert.Equal(volume, Read(Stl(files, body)).Volume, volume * 1e-6);
            Assert.Equal(0, Read(Stl(files, body)).Low[2]);
        }

        var sheet = Sheet(files);
        Assert.Contains("pas vérifié ; aucun procédé choisi", sheet, StringComparison.Ordinal);
        Assert.DoesNotContain(": bon", sheet, StringComparison.Ordinal);
        Assert.Contains("not verified; no process is chosen", Sheet(await Files(objects, null, "en")), StringComparison.Ordinal);
    }

    [Fact]
    public void Each_Reason_Of_The_Checks_Has_Its_Text()
    {
        foreach (var field in new[] { typeof(MakingReason), typeof(FitReason) }.SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static)).Where(field => field.IsLiteral))
            Assert.Contains((string)field.GetRawConstantValue()!, MakingSheetExport.Words.Keys);
        Assert.All(Design.Contracts.Fits.FitRecord.Functions, function => Assert.Contains(function, MakingSheetExport.Words.Keys));
    }

    // The reader of .NET is the second way: it checks each sum and each name.
    [Fact]
    public void The_Zip_Opens_With_Another_Reader_And_Has_One_Form()
    {
        (string, byte[])[] files = [("b.txt", Encoding.UTF8.GetBytes("deux")), ("a é.stl", [.. Enumerable.Range(0, 5000).Select(i => (byte)(i * 7))]), ("empty", [])];
        var zip = StoredZip.Write(files)!;
        Assert.Equal(zip, StoredZip.Write([.. files.Reverse()]));
        using var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
        Assert.Equal(["a é.stl", "b.txt", "empty"], archive.Entries.Select(entry => entry.FullName));
        foreach (var entry in archive.Entries)
        {
            using var content = new MemoryStream();
            using (var stream = entry.Open())
                stream.CopyTo(content);
            Assert.Equal(files.Single(file => file.Item1 == entry.FullName).Item2, content.ToArray());
            Assert.Equal(new DateTime(1980, 1, 1), entry.LastWriteTime.DateTime);
        }
    }
}
