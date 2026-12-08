using System;
using UnityEngine.UIElements;

namespace RobotArm.Engine.UI
{
    /// <summary>A titled box with helpers for the elements all panels use.</summary>
    public abstract class Panel : VisualElement
    {
        protected Panel(string title)
        {
            AddToClassList("arm-panel");
            var label = new Label(title);
            label.AddToClassList("arm-title");
            Add(label);
        }

        protected static VisualElement AddRow(VisualElement parent)
        {
            var row = new VisualElement();
            row.AddToClassList("arm-row");
            parent.Add(row);
            return row;
        }

        protected static Button AddButton(VisualElement parent, string text, Action onClick)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("arm-button");
            parent.Add(button);
            return button;
        }
    }
}
