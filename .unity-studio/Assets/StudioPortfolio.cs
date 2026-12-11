using System;
using System.Collections;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Scripting;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public sealed class StudioPortfolio : MonoBehaviour
{
    [SerializeField] private StudioCamera studioCamera;
    [SerializeField] private TextAsset catalog;
    [SerializeField] private StyleSheet styles;
    [SerializeField] private Texture2D[] pictures;

    private VisualElement screen;
    private Catalog content;
    private bool motion = true;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void StudioPlayerReady();
#endif

    public void Configure(StudioCamera camera, TextAsset data, StyleSheet styleSheet, Texture2D[] images)
    {
        studioCamera = camera;
        catalog = data;
        styles = styleSheet;
        pictures = images;
    }

    private IEnumerator Start()
    {
        content = JsonUtility.FromJson<Catalog>(catalog.text);
        var root = GetComponent<UIDocument>().rootVisualElement;
        root.styleSheets.Add(styles);
        screen = new VisualElement();
        screen.AddToClassList("studio-screen");
        screen.RegisterCallback<GeometryChangedEvent>(evt => screen.EnableInClassList("compact", evt.newRect.width < 760f));
        root.Add(screen);
        ShowRoom();

        yield return new WaitForEndOfFrame();
#if UNITY_WEBGL && !UNITY_EDITOR
        StudioPlayerReady();
#endif
    }

    [Preserve]
    public void SetMotion(string value) => motion = value == "on";

    private void ShowRoom()
    {
        VisualElement panel = OpenPanel("Explore the studio", null, "room");
        panel.AddToClassList("studio-overview");
        var list = CreateScroll(panel);
        list.Add(StudioButton("Projects  ↗", ShowProjects));
        foreach (Section item in content.sections)
            list.Add(StudioButton(item.title + "  ↗", () => ShowSection(item)));

        AddHotspot("Honey Management", "honey", "honey-spot");
        AddHotspot("Legal Consultation", "legal", "legal-spot");
    }

    private void AddHotspot(string title, string key, string style)
    {
        Entry entry = content.projects.Single(item => item.key == key);
        Button button = StudioButton("●  " + title, () => ShowProject(entry, ShowRoom));
        button.AddToClassList("studio-hotspot");
        button.AddToClassList(style);
        screen.Add(button);
    }

    private void ShowSection(Section section)
    {
        var list = CreateScroll(OpenPanel(section.title, ShowRoom, "room"));
        foreach (Entry entry in section.entries)
            AddEntry(list, entry);
    }

    private void ShowProjects()
    {
        var list = CreateScroll(OpenPanel("Projects", ShowRoom, "room"));
        foreach (Entry project in content.projects.Where(item => !item.isTemplate))
            list.Add(StudioButton(project.title + "  ↗", () => ShowProject(project, ShowProjects)));

        var heading = TextLabel("Original template examples", "card-title");
        heading.AddToClassList("template-heading");
        list.Add(heading);
        list.Add(TextLabel("Examples by @rajaprerak from the original site template.", "body-text"));
        foreach (Entry project in content.projects.Where(item => item.isTemplate))
            list.Add(StudioButton(project.title + "  ↗", () => ShowProject(project, ShowProjects)));
    }

    private void ShowProject(Entry project, Action back)
    {
        var list = CreateScroll(OpenPanel(project.title, back, project.key));
        AddEntry(list, project, false);
        if (!string.IsNullOrEmpty(project.demo))
        {
            var result = TextLabel(project.demo, "body-text");
            result.style.display = DisplayStyle.None;
            string label = project.key == "honey" ? "Simulate an order" : "See a consultation";
            list.Add(StudioButton(label, () => result.style.display = DisplayStyle.Flex));
            list.Add(result);
        }
    }

    private VisualElement OpenPanel(string title, Action back, string view)
    {
        studioCamera.SetView(view + (motion ? ":move" : ":snap"));
        screen.Clear();
        var panel = new VisualElement();
        panel.AddToClassList("studio-panel");
        if (back != null)
        {
            Button button = StudioButton("← Back", back);
            button.AddToClassList("studio-back");
            panel.Add(button);
        }

        panel.Add(TextLabel(title, "heading"));
        screen.Add(panel);
        return panel;
    }

    private static ScrollView CreateScroll(VisualElement panel)
    {
        var list = new ScrollView(ScrollViewMode.Vertical);
        list.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        panel.Add(list);
        return list;
    }

    private void AddEntry(VisualElement container, Entry entry, bool showTitle = true)
    {
        var card = new VisualElement();
        card.AddToClassList("card");
        if (showTitle)
            card.Add(TextLabel(entry.title, "card-title"));
        if (!string.IsNullOrEmpty(entry.meta))
            card.Add(TextLabel(entry.meta, "meta"));

        Texture2D picture = pictures.FirstOrDefault(texture => texture.name == entry.image);
        if (picture != null)
        {
            var image = new Image { image = picture, scaleMode = ScaleMode.ScaleToFit };
            image.AddToClassList(entry.image == "d5data" ? "logo" : "picture");
            card.Add(image);
        }

        foreach (string paragraph in entry.paragraphs)
            card.Add(TextLabel(paragraph, "body-text"));
        foreach (string item in entry.items)
        {
            Label bullet = TextLabel("• " + item, "body-text");
            bullet.AddToClassList("bullet");
            card.Add(bullet);
        }

        foreach (Link link in entry.links)
            card.Add(StudioButton(link.label + "  ↗", () => Application.OpenURL(link.address)));
        container.Add(card);
    }

    private static Label TextLabel(string text, string style)
    {
        var label = new Label(text) { enableRichText = false };
        label.AddToClassList(style);
        return label;
    }

    private static Button StudioButton(string label, Action click)
    {
        var button = new Button(click) { text = label, enableRichText = false };
        button.AddToClassList("studio-button");
        return button;
    }

    [Serializable] private sealed class Catalog { public Section[] sections; public Entry[] projects; }
    [Serializable] private sealed class Section { public string title; public Entry[] entries; }
    [Serializable] private sealed class Link { public string label; public string address; }
    [Serializable] private sealed class Entry
    {
        public string key;
        public string title;
        public string meta;
        public string image;
        public string[] paragraphs;
        public string[] items;
        public Link[] links;
        public string demo;
        public bool isTemplate;
    }
}
