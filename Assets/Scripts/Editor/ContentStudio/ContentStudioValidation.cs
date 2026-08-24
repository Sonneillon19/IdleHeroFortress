#if UNITY_EDITOR
using System;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio
{
    public enum ContentStudioValidationSeverity
    {
        Info,
        Warning,
        Error
    }

    public sealed class ContentStudioValidationIssue
    {
        public ContentStudioValidationSeverity Severity { get; }
        public string Module { get; }
        public string Message { get; }
        public UnityEngine.Object Context { get; }
        public Action FixAction { get; }
        public string FixLabel { get; }

        public bool CanFix => FixAction != null;

        public ContentStudioValidationIssue(
            ContentStudioValidationSeverity severity,
            string module,
            string message,
            UnityEngine.Object context = null,
            Action fixAction = null,
            string fixLabel = "Fix")
        {
            Severity = severity;
            Module = module;
            Message = message;
            Context = context;
            FixAction = fixAction;
            FixLabel = string.IsNullOrWhiteSpace(fixLabel) ? "Fix" : fixLabel;
        }
    }
}
#endif
