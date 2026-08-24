#if UNITY_EDITOR
using System.Collections.Generic;

namespace IdleHeroFortress.EditorTools.ContentStudio
{
    public interface IContentStudioModule
    {
        string Id { get; }
        string DisplayName { get; }
        int SortOrder { get; }
        bool IsEnabled { get; }
        string DisabledReason { get; }

        void OnSelected(ContentStudioContext context);
        void DrawGUI(ContentStudioContext context);
        IEnumerable<ContentStudioValidationIssue> Validate(ContentStudioContext context);
    }
}
#endif
