# Trial of the wall rule of B1.2 in the engine

Date: 2026-12-24. Engine: v0.624, in a clone. This is a trial to compare three readings of the rule. It is not the code of B1.2: the row still takes its answers from another agent, writes its own code and its own tests.

The variable of the environment WALLMODE chooses the form: `place` = form C, the rule of `registry.md` 6; `drop` = form B; empty = the engine of v0.624; each other value = form A. The other forms are wrong, and the table shows why.

| Body | v0.624 | A. Pair fails: split it, as today | B. Pair fails: drop it | C. Rule below |
|---|---|---|---|---|
| Good lid (`objects.md` 3.2) | 0.1285 | `E-CHECK-WORK-LIMIT` | 1.6 | 1.6 |
| Good box with its bumps | 0.4 | `E-CHECK-WORK-LIMIT` | 1.6 | 1.6 |
| V hollow of 50 degrees, 0.3 left | 0.3 | 0.3 | **5.0** | 0.3 |
| V hollow of 30 and of 60 degrees | 0.3 | 0.3 | **5.0** | 0.3 |
| V hollow of 50, a groove across it | 0.3 | - | **3.0** | 0.3 |
| Triangular hole of 60 | 0.3 | 0.3 | 0.3 | 0.3 |
| Pin of 3 mm | 2.01 | `E-CHECK-WORK-LIMIT` | 2.57 | 2.57 |
| Round 3 on 2.0; round 2.4 on 1.6 | 1.584; 1.267 | - | same | same |
| Hinge base; hinge lid | 2.003; 1.941 | - | same | same |

Form A splits a pair that fails, and reaches the limit of 150,000 tests. Form B drops the pair after one test at one end, and loses a V hollow: a false "bon". With form C, the 18 tests of today on these checks pass.

Not tried: free forms, an imported STL, a large body, Linux and macOS, the speed.

```diff
diff --git a/Engine.Core/Queries/CheckPrintMeasuresQueryHandler.cs b/Engine.Core/Queries/CheckPrintMeasuresQueryHandler.cs
index 948b5107..ea4f8d0a 100644
--- a/Engine.Core/Queries/CheckPrintMeasuresQueryHandler.cs
+++ b/Engine.Core/Queries/CheckPrintMeasuresQueryHandler.cs
@@ -278,10 +278,42 @@ public sealed class CheckPrintMeasuresQueryHandler : IQueryHandler, ISplitQueryH
                 var whole = NearestPoints.Between(pieceP, pieceQ);
                 if (Exact.LengthTolerance.IsContactGap(whole.Squared))
                     continue;
+                if (Mode == "place" && !Wide(pieceP.Normal, pieceQ.Normal))
+                {
+                    var v = whole.B - whole.A;
+                    if (!(pieceP.Normal.Dot(v).Sign < 0 && pieceQ.Normal.Dot(v).Sign > 0))
+                        continue;
+                }
+
                 Add(item with { Part = pieceP, Other = pieceQ, Nearest = whole }, whole.Squared);
                 continue;
             }
 
+            if (Mode == "place" && !Wide(tree.Pieces[item.P].Normal, tree.Pieces[item.Q].Normal))
+            {
+                var near = item.Nearest!.Value;
+                foreach (var place in Places(tree, item.Part, item.Other!, near.A, near.B))
+                {
+                    switch (Through(tree, place, place + (near.B - near.A), work))
+                    {
+                        case null:
+                            return null;
+                        case true:
+                            continue;
+                    }
+
+                    switch (NearestPlace(tree, place, place + (near.B - near.A), work))
+                    {
+                        case null:
+                            return null;
+                        case true:
+                            return new Wall(new NearestPoints.Pair(near.Squared, place, place + (near.B - near.A)), complete);
+                    }
+                }
+
+                continue;
+            }
+
             // A pair of parts with its nearest points.
             var (nP, nQ) = (tree.Pieces[item.P].Normal, tree.Pieces[item.Q].Normal);
             var pair = item.Nearest!.Value;
@@ -293,10 +325,23 @@ public sealed class CheckPrintMeasuresQueryHandler : IQueryHandler, ISplitQueryH
                     case null:
                         return null;
                     case false:
-                        return new Wall(pair, complete);
+                        if (Mode == "" || Wide(nP, nQ))
+                            return new Wall(pair, complete);
+                        switch (NearestPlace(tree, pair.A, pair.B, work))
+                        {
+                            case null:
+                                return null;
+                            case true:
+                                return new Wall(pair, complete);
+                        }
+
+                        break;
                 }
             }
 
+            if (Mode == "drop" && !Wide(nP, nQ))
+                continue;
+
             if (item.Depth == depth)
             {
                 complete = false;
@@ -320,6 +365,134 @@ public sealed class CheckPrintMeasuresQueryHandler : IQueryHandler, ISplitQueryH
         return new Wall(null, complete);
     }
 
+    private static readonly string Mode = Environment.GetEnvironmentVariable("WALLMODE") ?? "";
+
+    private static bool Wide(Vector3R nP, Vector3R nQ)
+    {
+        var d = nP.Dot(nQ);
+        return (d * d * 4).CompareTo(nP.Dot(nP) * nQ.Dot(nQ)) >= 0;
+    }
+
+    // The places where the shortest vector v = b - a of two faces is reached: one point, or the middles of the parts of one segment.
+    private static List<Vector3R> Places(NearestPoints.Tree tree, NearestPoints.Piece p, NearestPoints.Piece q, Vector3R a, Vector3R b)
+    {
+        var v = b - a;
+        var most = p.Vertices.Max(x => x.Dot(v));
+        var least = q.Vertices.Min(x => x.Dot(v));
+        var sa = Ends(p.Vertices.Where(x => x.Dot(v) == most).ToList());
+        var sb = Ends(q.Vertices.Where(x => x.Dot(v) == least).Select(x => x - v).ToList());
+        if (sa.Count == 1 || sb.Count == 1)
+            return [a];
+        var (line, other) = sa.Count == 2 ? (sa, sb) : (sb, sa);
+        var (o, d) = (line[0], line[1] - line[0]);
+        var (low, high) = (Rational.Zero, Rational.One);
+        if (other.Count == 2)
+        {
+            if (!(other[1] - other[0]).Cross(d).Dot((other[1] - other[0]).Cross(d)).IsZero)
+                return [a];
+            var (t0, t1) = ((other[0] - o).Dot(d) / d.Dot(d), (other[1] - o).Dot(d) / d.Dot(d));
+            low = Greater(low, Less(t0, t1));
+            high = Less(high, Greater(t0, t1));
+        }
+        else
+        {
+            var n = sa.Count == 2 ? q.Normal : p.Normal;
+            for (var i = 0; i < other.Count; i++)
+            {
+                var inward = n.Cross(other[(i + 1) % other.Count] - other[i]);
+                var (at, along) = (inward.Dot(o - other[i]), inward.Dot(d));
+                if (along.IsZero)
+                    continue;
+                var t = Rational.Zero - (at / along);
+                if (along.Sign > 0)
+                    low = Greater(low, t);
+                else
+                    high = Less(high, t);
+            }
+        }
+
+        if (!(low < high))
+            return [a];
+        var cuts = new SortedSet<Rational>(Comparer<Rational>.Create((x, y) => x.CompareTo(y))) { low, high };
+        var dd = d.Dot(d);
+        var ends = new NearestPoints.Piece([o + (d * low), o + (d * high)]);
+        var shifted = new NearestPoints.Piece([o + (d * low) + v, o + (d * high) + v]);
+        foreach (var piece in tree.Pieces)
+        {
+            foreach (var (seg, from) in new[] { (ends, o), (shifted, o + v) })
+            {
+                if (!NearestPoints.BoxGap(piece, seg).IsZero)
+                    continue;
+                foreach (var w in piece.Vertices)
+                {
+                    var r = w - from;
+                    var c = r.Cross(d);
+                    if (!c.Dot(c).IsZero)
+                        continue;
+                    var t = r.Dot(d) / dd;
+                    if (low < t && t < high)
+                        cuts.Add(t);
+                }
+            }
+        }
+
+        var list = cuts.ToList();
+        return [.. Enumerable.Range(0, list.Count - 1).Select(i => o + (d * ((list[i] + list[i + 1]) / 2)))];
+    }
+
+    private static Rational Greater(Rational x, Rational y) => x < y ? y : x;
+
+    private static Rational Less(Rational x, Rational y) => x < y ? x : y;
+
+    // The two ends of a set of points of one line, or the set itself.
+    private static List<Vector3R> Ends(List<Vector3R> x)
+    {
+        if (x.Count < 3)
+            return x;
+        var d = x[1] - x[0];
+        if (x.Any(p => !(p - x[0]).Cross(d).Dot((p - x[0]).Cross(d)).IsZero))
+            return x;
+        var order = x.OrderBy(p => p.Dot(d), Comparer<Rational>.Create((a, b) => a.CompareTo(b))).ToList();
+        return [order[0], order[^1]];
+    }
+
+    private static bool? NearestPlace(NearestPoints.Tree tree, Vector3R a, Vector3R b, NearestPoints.WorkCount work)
+    {
+        var l = (b - a).Dot(b - a);
+        var (pa, pb) = (new NearestPoints.Piece([a, a]), new NearestPoints.Piece([b, b]));
+        var stack = new Stack<int>();
+        stack.Push(0);
+        while (stack.Count > 0)
+        {
+            var node = tree.Nodes[stack.Pop()];
+            if (work.Add(1))
+                return null;
+            if (!NearestPoints.Gap(node.Low, node.High, pa.Low, pa.High).IsZero && !NearestPoints.Gap(node.Low, node.High, pb.Low, pb.High).IsZero)
+                continue;
+            if (!node.Leaf)
+            {
+                stack.Push(node.Right);
+                stack.Push(node.Left);
+                continue;
+            }
+
+            for (var k = node.Start; k < node.Start + node.Count; k++)
+            {
+                var piece = tree.Pieces[tree.Order[k]];
+                if (!piece.IsPolygon)
+                    continue;
+                if (work.Add(piece.Vertices.Count))
+                    return null;
+                if (NearestPoints.BoxGap(piece, pa).IsZero && NearestPoints.Between(piece, pa).Squared.IsZero && NearestPoints.Between(piece, pb).Squared < l)
+                    return false;
+                if (NearestPoints.BoxGap(piece, pb).IsZero && NearestPoints.Between(piece, pb).Squared.IsZero && NearestPoints.Between(piece, pa).Squared < l)
+                    return false;
+            }
+        }
+
+        return true;
+    }
+
     // One item of the search: a pair of nodes (P < 0), a pair of pieces P and Q of the tree (Part null), or a pair of parts of P and
     // Q with its nearest points and its depth.
     private sealed record Item(int NodeA, int NodeB, int P, int Q, NearestPoints.Piece? Part, NearestPoints.Piece? Other, int Depth, NearestPoints.Pair? Nearest);
```
