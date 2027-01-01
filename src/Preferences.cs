using System;
using System.IO;
using System.Xml.Serialization;

namespace Flux
{
    public enum Sound { Phone, Scrcpy, Bridge }

    public class Preferences
    {
        public string Address = "";
        public string Tools = "";
        public string Folder = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
        public Sound Audio;
        public bool Fullscreen;
        public int Size = 1600, Fps = 60, Mbps = 8;

        public static readonly int[,] Presets = {
            { 1024, 45, 4 }, { 1600, 60, 8 }, { 1920, 90, 14 }, { 2560, 60, 20 }
        };

        public int Preset {
            get {
                for (int i = 0; i < Presets.GetLength(0); i++)
                    if (Size == Presets[i,0] && Fps == Presets[i,1] && Mbps == Presets[i,2]) return i;
                return -1;
            }
        }

        public void Select(int i)
        {
            Size = Presets[i,0];
            Fps = Presets[i,1];
            Mbps = Presets[i,2];
        }

        public static bool Valid(int size, int fps, int mbps)
        {
            return size >= 320 && size <= 4096 && fps >= 1 && fps <= 240 && mbps >= 1 && mbps <= 100;
        }

        static readonly string FilePath = Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData), "FLUX", "settings.xml");

        public static Preferences Load()
        {
            try {
                using (var stream = File.OpenRead(FilePath)) {
                    var p = (Preferences)new XmlSerializer(typeof(Preferences)).Deserialize(stream);
                    if (!Valid(p.Size, p.Fps, p.Mbps)) p.Select(1);
                    return p;
                }
            } catch (Exception) { return new Preferences(); }
        }

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            using (var stream = File.Create(FilePath + ".tmp"))
                new XmlSerializer(typeof(Preferences)).Serialize(stream, this);
            if (File.Exists(FilePath)) File.Replace(FilePath + ".tmp", FilePath, null);
            else File.Move(FilePath + ".tmp", FilePath);
        }
    }
}
