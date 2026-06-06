using Melanchall.DryWetMidi.Common;

namespace Melanchall.DryWetMidi.Tests.Utilities
{
    internal static class NamesProvider
    {
        #region Methods

        public static string GetRandomVirtualDeviceName()
        {
            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

            var random = Random.Instance;
            var name = new char[8];
            
            for (int i = 0; i < name.Length; i++)
            {
                name[i] = alphabet[random.Next(alphabet.Length)];
            }
            
            return "VIRT_" + new string(name);
        }

        #endregion
    }
}
