#if UNITY_EDITOR
using System;
using System.Collections.Generic;

namespace IdleHeroFortress.EditorTools.ContentStudio
{
    public sealed class ContentStudioContext
    {
        private readonly Action<string, MessageType> notifier;

        public ContentStudioSettings Settings { get; }
        public IReadOnlyList<IContentStudioModule> Modules { get; internal set; }

        public ContentStudioContext(ContentStudioSettings settings, Action<string, MessageType> notifier)
        {
            Settings = settings;
            this.notifier = notifier;
        }

        public void Notify(string message, MessageType type = MessageType.Info)
        {
            notifier?.Invoke(message, type);
        }
    }

    public enum MessageType
    {
        Info,
        Success,
        Warning,
        Error
    }
}
#endif
