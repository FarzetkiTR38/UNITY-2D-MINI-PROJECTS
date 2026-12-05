using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ShapesAuthoring
{
    public class Subject
    {
        public int level { get; set; }
        public string title { get; set; }
        public string[] palette { get; set; }
        public string[] rows { get; set; }
    }
    public class Subjects { public Subject[] levels { get; set; } }

    internal static class CampaignWriter
    {
        private static int completed, failures;
        public static int Main(string[] args)
        {
            var json = new JavaScriptSerializer { MaxJsonLength = 32000000 };
            string source = File.ReadAllText(args[0]);
            var all = json.Deserialize<Subjects>(source).levels;
            string work = args[1]; Directory.CreateDirectory(work);
            int start = int.Parse(args[2]), end = int.Parse(args[3]), workers = int.Parse(args[4]);
            int attempts = int.Parse(args[5]);
            Parallel.ForEach(all.Where(s => s.level >= start && s.level <= end),
                new ParallelOptions { MaxDegreeOfParallelism = workers }, subject =>
            {
                try
                {
                    var board = Generate(subject, attempts);
                    string name = Path.Combine(work, subject.level.ToString("D4") + ".bin");
                    File.WriteAllBytes(name, board);
                }
                catch (Exception e)
                {
                    Interlocked.Increment(ref failures);
                    Console.Error.WriteLine("FAIL {0} {1}: {2}", subject.level, subject.title, e.Message);
                }
                int processed = Interlocked.Increment(ref completed);
                if (processed % 25 == 0) Console.WriteLine("Processed {0}, failed {1}", processed, failures);
            });
            Console.WriteLine("Processed {0}, failed {1}", completed, failures);
            return failures == 0 ? 0 : 1;
        }

        private static byte[] Generate(Subject subject, int attempts)
        {
            var rng = new Random(subject.level * 7919 + 49999);
            double progress = Math.Max(0, Math.Min(1, (subject.level - 51) / 949.0));
            int ideal = (int)Math.Round(32 + 7 * progress);
            double best = double.NegativeInfinity;
            byte[] record = null; int valid = 0;
            // Most shapes find several boards quickly. For hard contours extend the
            // search only when the first pass produced no eligible puzzle at all.
            bool extendedSearch = false;
            for (int k = 0; k < Math.Max(3000, attempts) && valid < 8; k++)
            {
                if (k == attempts) extendedSearch = valid == 0;
                if (k >= attempts && !extendedSearch) break;
                var brush = new Brush(subject.rows, subject.palette.Length, rng);
                int aim = Math.Max(25, ideal - k % 7);
                var paths = brush.Peel(aim, k % 5 - 1);
                if (paths == null || !PathBudget.Fit(brush, paths, rng)) continue;
                var graph = new Orientation(brush, paths);
                Difficulty measured;
                ulong flip = graph.Optimize(progress, rng, out measured);
                if (!measured.Complete || measured.Directions < 4 || measured.Layers < 3 || measured.Open > paths.Count * .58) continue;
                int correct = 0; var hit = new int[subject.palette.Length + 1];
                var total = new int[hit.Length];
                foreach (var arrow in paths)
                {
                    int ink = brush.Dominant(arrow, arrow.Length);
                    foreach (int position in arrow)
                    {
                        int cell = brush.Ink[position]; total[cell]++;
                        if (cell == ink) { correct++; hit[ink]++; }
                    }
                }
                double balance = 0; int significant = 0;
                for (int i = 1; i < hit.Length; i++)
                {
                    if (total[i] < 3) continue;
                    balance += (double)hit[i] / total[i]; significant++;
                }
                double fidelity = (double)correct / brush.CellCount;
                double score = measured.Score(progress) + 10 * fidelity + 12 * balance / Math.Max(1, significant)
                    - .55 * Math.Abs(paths.Count - ideal);
                if (score > best)
                {
                    best = score;
                    for (int i = 0; i < paths.Count; i++) if ((flip & (1UL << i)) != 0) Array.Reverse(paths[i]);
                    record = Record(subject, brush, paths);
                }
                valid++;
            }
            if (record == null) throw new InvalidDataException("no 30-40 arrow covering");
            return record;
        }

        private static byte[] Record(Subject subject, Brush brush, List<int[]> paths)
        {
            var title = Encoding.UTF8.GetBytes(subject.title);
            if (title.Length > 255) throw new InvalidDataException("oversized title");
            using (var buffer = new MemoryStream())
            using (var writer = new BinaryWriter(buffer))
            {
                writer.Write((byte)title.Length); writer.Write(title);
                writer.Write((byte)brush.Width); writer.Write((byte)brush.Height); writer.Write((byte)paths.Count);
                foreach (var path in paths)
                {
                    string color = subject.palette[brush.Dominant(path, path.Length) - 1].TrimStart('#');
                    for (int c = 0; c < 6; c += 2) writer.Write(byte.Parse(color.Substring(c, 2), NumberStyles.HexNumber));
                    writer.Write((byte)path.Length);
                    writer.Write((byte)(path[0] % brush.Pitch - 1)); writer.Write((byte)(path[0] / brush.Pitch - 1));
                    for (int first = 1; first < path.Length; first += 4)
                    {
                        byte packed = 0;
                        for (int j = first; j < Math.Min(first + 4, path.Length); j++)
                        {
                            int direction = Array.IndexOf(brush.Steps, path[j] - path[j - 1]);
                            if (direction < 0) throw new InvalidDataException("non-unit path");
                            packed |= (byte)(direction << (2 * (j - first)));
                        }
                        writer.Write(packed);
                    }
                }
                return buffer.ToArray();
            }
        }
    }
}
