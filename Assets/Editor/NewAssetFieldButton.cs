using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Behavior.GraphFramework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

// What the + next to a field asks for, and how it makes the asset from the answers.
internal sealed class NewAssetForm
{
    public readonly string Title;
    public readonly (string Label, bool Multiline)[] Fields; // the first one must be filled in
    public readonly Func<string[], Object> Create;           // gets the trimmed answers in field order
    public bool OpenInInspector;                              // for assets that are filled in after they're made

    public NewAssetForm(string title, Func<string[], Object> create, params (string Label, bool Multiline)[] fields)
    {
        Title = title;
        Create = create;
        Fields = fields;
    }
}

// Puts a + next to Behavior Inspector fields of the asset types below, on any node. It asks for the form's values,
// then fills the field with the asset it makes. Each asset type's form lives in its own *Assets editor class.
// Double-clicking one of those fields shows its asset in the Inspector.
[InitializeOnLoad]
internal static class NewAssetFieldButton
{
    private static readonly Dictionary<Type, NewAssetForm> k_Forms = new()
    {
        [typeof(StorylineAsset)] = StorylineAssets.Form,
        [typeof(Song)] = SongAssets.Form,
        [typeof(Conversation)] = ConversationAssets.Form,
    };

    private const double k_IntervalSeconds = 0.25;
    private const string k_ButtonName = "NewAssetButton";

    private static double s_NextCheck;

    static NewAssetFieldButton() => EditorApplication.update += Update;

    // The Inspector recreates its rows after every change, so new ones are looked for a few times a second.
    private static void Update()
    {
        if (EditorApplication.timeSinceStartup < s_NextCheck) return;
        s_NextCheck = EditorApplication.timeSinceStartup + k_IntervalSeconds;

        foreach (EditorWindow window in new[] { EditorWindow.mouseOverWindow, EditorWindow.focusedWindow })
        {
            if (window != null && window.GetType().Name == "BehaviorWindow")
                window.rootVisualElement.Query(className: "Inspector-FieldContainer").ForEach(AddButton);
        }
    }

    private static void AddButton(VisualElement row)
    {
        if (row.Q(k_ButtonName) != null) return;
        BaseLinkField link = row.Q<BaseLinkField>();
        if (link == null || !k_Forms.TryGetValue(link.LinkVariableType, out NewAssetForm form)) return;

        var button = new Button { name = k_ButtonName, text = "+", tooltip = $"{form.Title}, or the existing one with the {form.Fields[0].Label} you type" };
        button.style.width = 20;
        button.style.height = 18;
        button.style.marginLeft = 2;
        button.style.paddingLeft = 0;
        button.style.paddingRight = 0;
        button.clicked += () => UnityEditor.PopupWindow.Show(button.worldBound, new FormPopup(form, link));
        row.Insert(row.IndexOf(link) + 1, button);

        link.RegisterCallback<PointerDownEvent>(evt =>
        {
            if (evt.button == 0 && evt.clickCount == 2 && link.Q<BaseField<Object>>()?.value is Object asset && asset != null)
                ShowInInspector(asset);
        }, TrickleDown.TrickleDown);
    }

    private static void ShowInInspector(Object asset) => EditorApplication.delayCall += () =>
    {
        Selection.activeObject = asset;
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow"));
    };

    private sealed class FormPopup : PopupWindowContent
    {
        private const float k_Width = 340f;
        private const float k_LineHeight = 20f;
        private const float k_AreaHeight = 64f;
        private const string k_AreaPrefix = "area";

        private readonly NewAssetForm m_Form;
        private readonly BaseLinkField m_Link;
        private readonly string[] m_Values;
        private GUIStyle m_AreaStyle;
        private bool m_Focused;

        public FormPopup(NewAssetForm form, BaseLinkField link)
        {
            m_Form = form;
            m_Link = link;
            m_Values = form.Fields.Select(_ => string.Empty).ToArray();
        }

        public override Vector2 GetWindowSize() =>
            new(k_Width, 56f + m_Form.Fields.Sum(field => field.Multiline ? k_LineHeight + k_AreaHeight + 4f : k_LineHeight + 2f));

        public override void OnGUI(Rect rect)
        {
            m_AreaStyle ??= new GUIStyle(EditorStyles.textArea) { wordWrap = true };
            Event current = Event.current;
            // Enter in a multi-line field is a new line, not Create.
            bool enter = current.type == EventType.KeyDown && current.keyCode is KeyCode.Return or KeyCode.KeypadEnter
                && !GUI.GetNameOfFocusedControl().StartsWith(k_AreaPrefix);

            GUILayout.Label(m_Form.Title, EditorStyles.boldLabel);
            float labelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 130f;
            for (int i = 0; i < m_Form.Fields.Length; i++)
            {
                (string label, bool multiline) = m_Form.Fields[i];
                if (multiline)
                {
                    EditorGUILayout.LabelField(label);
                    GUI.SetNextControlName(k_AreaPrefix + i);
                    m_Values[i] = EditorGUILayout.TextArea(m_Values[i], m_AreaStyle, GUILayout.Height(k_AreaHeight));
                }
                else
                {
                    GUI.SetNextControlName("line" + i);
                    m_Values[i] = EditorGUILayout.TextField(label, m_Values[i]);
                }
            }
            EditorGUIUtility.labelWidth = labelWidth;

            if (!m_Focused)
            {
                EditorGUI.FocusTextInControl((m_Form.Fields[0].Multiline ? k_AreaPrefix : "line") + 0);
                m_Focused = true;
            }

            bool valid = !string.IsNullOrWhiteSpace(m_Values[0]);
            using (new EditorGUI.DisabledScope(!valid))
            {
                if ((GUILayout.Button("Create") || enter) && valid) Create();
            }
        }

        private void Create()
        {
            Object asset = m_Form.Create(m_Values.Select(value => value?.Trim() ?? string.Empty).ToArray());
            if (m_Link.panel != null) m_Link.SetValue(asset); // the row is gone if the Inspector was rebuilt meanwhile
            if (m_Form.OpenInInspector) ShowInInspector(asset);
            else EditorGUIUtility.PingObject(asset);
            editorWindow.Close();
        }
    }
}
