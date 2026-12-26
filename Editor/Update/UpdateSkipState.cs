using System;

namespace DTech.InAppFlex.Editor.Update
{
    [Serializable]
    internal sealed class UpdateSkipState
    {
        public bool SkipAlways;
        public string SkippedVersion;
    }
}
