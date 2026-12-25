using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bhabhi.UI
{
    /// <summary>Small builders for the shared components in DESIGN.md.</summary>
    internal static class Ui
    {
        /// <summary>Called for every button press, for click sound and haptics.</summary>
        public static Action Pressed { get; set; }

        /// <summary>A question ignores taps this long after it appears, so a double tap cannot answer it unread.</summary>
        internal static float QuestionGuardSeconds { get; set; } = DefaultQuestionGuardSeconds;
        internal const float DefaultQuestionGuardSeconds = 0.3f;

        public static T With<T>(this T element, string classes, params VisualElement[] children) where T : VisualElement
        {
            foreach (string c in classes.Split(' ', StringSplitOptions.RemoveEmptyEntries)) element.AddToClassList(c);
            foreach (VisualElement child in children) element.Add(child);
            return element;
        }

        public static VisualElement Box(string classes, params VisualElement[] children) => new VisualElement().With(classes, children);

        /// <summary>Lets an element appear softly instead of at once.</summary>
        public static void FadeIn(VisualElement element)
        {
            element.With("fade fade-start");
            // One frame later, because a change before the first style pass is not animated.
            element.schedule.Execute(() => element.RemoveFromClassList("fade-start")).StartingIn(1000 / 60);
        }

        public static Label Text(string text, string classes) => new Label(text) { pickingMode = PickingMode.Ignore }.With(classes);

        public static Button Button(string text, string classes, Action onClick) =>
            new Button(() =>
            {
                Pressed?.Invoke();
                onClick();
            }) { text = text }.With("btn " + classes);

        public static VisualElement Header(string backText, string title, Action onBack) =>
            Box("header", Button(backText, "btn-small", onBack), Text(title, "heading grow center"), Box("header-spacer"));

        public static VisualElement Pills<T>(IReadOnlyList<T> values, T selected, Func<T, string> label, Action<T> onSelect)
        {
            VisualElement row = Box("pills");
            foreach (T value in values)
            {
                Button pill = null;
                pill = Button(label(value), "pill", () =>
                {
                    foreach (VisualElement other in row.Children()) other.EnableInClassList("pill-on", other == pill);
                    onSelect(value);
                });
                pill.EnableInClassList("pill-on", EqualityComparer<T>.Default.Equals(value, selected));
                row.Add(pill);
            }
            return row;
        }

        public static VisualElement Switch(string label, bool value, Action<bool> onChange)
        {
            bool on = value;
            VisualElement track = Box("switch", Box("switch-knob"));
            track.EnableInClassList("switch-on", on);
            Button row = null;
            row = Button(string.Empty, "switch-row", () =>
            {
                on = !on;
                track.EnableInClassList("switch-on", on);
                onChange(on);
            });
            row.Add(Text(label, "body grow left"));
            track.pickingMode = PickingMode.Ignore;
            row.Add(track);
            return row;
        }

        public static ScrollView Scroll(params VisualElement[] children)
        {
            var view = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden };
            view.AddToClassList("grow");
            foreach (VisualElement child in children) view.Add(child);
            // The view shrinks when the keyboard opens. Wait a frame so its scroll range is up to date.
            view.RegisterCallback<GeometryChangedEvent>(_ => view.schedule.Execute(() => ShowTypedField(view)));
            view.RegisterCallback<FocusInEvent>(_ => view.schedule.Execute(() => ShowTypedField(view)));
            return view;
        }

        private static void ShowTypedField(ScrollView view)
        {
            if (!(view.focusController?.focusedElement is VisualElement focused)) return;
            TextField field = focused as TextField ?? focused.GetFirstAncestorOfType<TextField>();
            if (field != null && view.contentContainer.Contains(field)) view.ScrollTo(field);
        }

        /// <summary>A question over everything else, with a single button when <paramref name="no"/> is null. Returns it so callers can remove it.</summary>
        public static VisualElement Dialog(App app, string title, string body, string yes, string yesClass, Action onYes, string no, Action onNo = null, string noClass = "btn-secondary", VisualElement extra = null)
        {
            float opened = Time.realtimeSinceStartup;
            VisualElement overlay = Box("overlay");
            overlay.name = "dialog";
            VisualElement buttons = Box("dialog-buttons", Button(yes, yesClass, () => Answer(onYes)));
            if (no != null) buttons.Add(Button(no, noClass + " dialog-no", () => Answer(onNo)));
            VisualElement panel = Box("panel dialog", Text(title, "heading"), Text(body, "body gap"));
            if (extra != null) panel.Add(extra);
            panel.Add(buttons);
            overlay.Add(panel);
            app.AddOverlay(overlay);
            void Answer(Action then)
            {
                if (overlay.parent == null || Time.realtimeSinceStartup - opened < QuestionGuardSeconds) return;
                overlay.RemoveFromHierarchy();
                then?.Invoke();
            }
            return overlay;
        }
    }
}
