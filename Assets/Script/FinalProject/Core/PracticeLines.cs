using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace FP2.Captions
{
    // Text only. Keep both sides so the learner can choose a language later.
    public readonly struct PracticeLine
    {
        public readonly string English, Mandarin;
        public PracticeLine(string english, string mandarin)
        {
            English = english?.Trim();
            Mandarin = mandarin?.Trim();
        }

        public string InLanguage(bool mandarin) => mandarin ? Mandarin : English;
        public bool Complete => !string.IsNullOrEmpty(English) && !string.IsNullOrEmpty(Mandarin);
        public bool Fits => Complete && English.Length <= 1024 && Mandarin.Length <= 1024;
    }

    public sealed class PracticeLines
    {
        public const int Limit = 50;
        const string Version = "SpeakRoom-Lines-1";
        static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        readonly string path;
        List<PracticeLine> lines = new List<PracticeLine>();
        public int Count => lines.Count;
        public PracticeLine this[int index] => lines[index];

        public PracticeLines(string directory)
        {
            path = Path.Combine(directory, "practice-lines.dat");
            if (!File.Exists(path)) return;
            using var stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream, Utf8);
            if (stream.Length > 512 * 1024 || reader.ReadString() != Version) throw new InvalidDataException();
            int count = reader.ReadInt32();
            if (count < 0 || count > Limit) throw new InvalidDataException();
            for (int i = 0; i < count; i++)
            {
                var line = new PracticeLine(reader.ReadString(), reader.ReadString());
                if (!line.Fits || Contains(line)) throw new InvalidDataException();
                lines.Add(line);
            }
            if (stream.Position != stream.Length) throw new InvalidDataException();
        }

        public bool Contains(PracticeLine line) =>
            lines.Exists(x => x.English == line.English && x.Mandarin == line.Mandarin);

        public void Save(PracticeLine line)
        {
            if (!line.Fits) throw new ArgumentException("Expected one complete caption pair.");
            if (Contains(line)) return;
            if (Count >= Limit) throw new InvalidOperationException("Saved lines full.");
            var next = new List<PracticeLine>(lines);
            next.Insert(0, line);
            Commit(next);
        }

        public void RemoveAt(int index)
        {
            var next = new List<PracticeLine>(lines);
            next.RemoveAt(index);
            Commit(next);
        }

        void Replace(string temp)
        {
            if (!File.Exists(path))
            {
                File.Move(temp, path);
                return;
            }
            for (int attempt = 0; ; attempt++)
            {
                try { File.Replace(temp, path, null); return; }
                // A Windows reader may briefly hold the destination between successive saves.
                // Only retry an intact pair of files. Never delete the committed copy to force a write.
                catch (IOException) when (Path.DirectorySeparatorChar == '\\' && attempt < 3 &&
                                          File.Exists(path) && File.Exists(temp))
                {
                    System.Threading.Thread.Sleep(5 << attempt);
                }
            }
        }

        void Commit(List<PracticeLine> next)
        {
            // Publish to the UI only after replacing the file. No backup containing removed text.
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var writer = new BinaryWriter(stream, Utf8))
                {
                    writer.Write(Version);
                    writer.Write(next.Count);
                    foreach (var line in next)
                    {
                        writer.Write(line.English);
                        writer.Write(line.Mandarin);
                    }
                    writer.Flush();
                    stream.Flush(true);
                }
                Replace(temp);
                lines = next;
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
