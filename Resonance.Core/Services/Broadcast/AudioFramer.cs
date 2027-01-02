namespace Resonance.Services.Broadcast
{
    /// <summary>
    /// Découpe le son capturé, reçu par morceaux de taille quelconque, en blocs de 20 ms
    /// (48 000 Hz, stéréo, 16 bits). Ce qui ne remplit pas un bloc attend l'appel suivant.
    /// </summary>
    public sealed class AudioFramer
    {
        public const int FrameBytes = 3_840;

        private byte[] _frame = new byte[FrameBytes];
        private int _filled;

        /// <summary>Chaque bloc donné à <paramref name="onFrame"/> est un tableau neuf, que l'appelant peut garder.</summary>
        public void Push(ReadOnlySpan<byte> data, Action<byte[]> onFrame)
        {
            while (!data.IsEmpty)
            {
                var taken = Math.Min(data.Length, FrameBytes - _filled);
                data[..taken].CopyTo(_frame.AsSpan(_filled));
                _filled += taken;
                data = data[taken..];

                if (_filled == FrameBytes)
                {
                    var complete = _frame;
                    _frame = new byte[FrameBytes];
                    _filled = 0;
                    onFrame(complete);
                }
            }
        }
    }
}
