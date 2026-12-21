using SolitaireCollection.Core;
using System.IO;
using System.Media;

namespace SolitaireCollection.Desktop;

internal static class Sounds
{
    private const int Rate = 22050;
    private static readonly Random Noise = new(8);
    private static readonly SoundPlayer Card = Wave(.082, t =>
        (.17 * Math.Sin(Math.Tau * 235 * t) + .36 * (Noise.NextDouble() - .5)) * Math.Exp(-54 * t));
    private static readonly SoundPlayer Tick = Wave(.115, t =>
        (.13 * Math.Sin(Math.Tau * (590 + 1250 * t) * t) + .04 * Math.Sin(Math.Tau * 1200 * t)) * Math.Exp(-34 * t));
    private static readonly SoundPlayer Chime = Wave(1.05, t =>
        Note(t, 523.25) + Note(t - .105, 659.25) + Note(t - .21, 784) + Note(t - .33, 1046.5));

    private static double Note(double t, double pitch) => t < 0 ? 0 :
        .18 * Math.Min(1, t * 240) * Math.Exp(-6.8 * t) * Math.Sin(Math.Tau * t * pitch);

    private static SoundPlayer Wave(double length, Func<double, double> sample)
    {
        int frames = (int)(length * Rate);
        var buffer = new MemoryStream();
        using (var wav = new BinaryWriter(buffer, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            wav.Write("RIFF"u8); wav.Write(36 + frames * 2); wav.Write("WAVEfmt "u8);
            wav.Write(16); wav.Write((short)1); wav.Write((short)1);
            wav.Write(Rate); wav.Write(Rate * 2); wav.Write((short)2); wav.Write((short)16);
            wav.Write("data"u8); wav.Write(frames * 2);
            for (int i = 0; i < frames; i++) wav.Write((short)(sample((double)i / Rate) * 32767));
        }
        buffer.Position = 0;
        return new SoundPlayer(buffer);
    }

    public static void Move(GameKind game) => (game <= GameKind.TriPeaks ? Card : Tick).Play();
    public static void Win() => Chime.Play();
}
