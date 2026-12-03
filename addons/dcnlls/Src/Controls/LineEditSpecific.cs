using System;
using Godot;

namespace DCNLLS.Controls;

public partial class LineEditSpecific : LineEdit
{
    [Export] public string[] BlackList { get; set; } = new string[0];

    public override void _Ready()
    {
        TextChanged += OnTextChanged;
    }

    private void OnTextChanged(string newtext)
    {
        foreach (string replace in BlackList)
        {
            if (newtext.Contains(replace))
                DeleteText(newtext.IndexOf(replace, StringComparison.Ordinal), newtext.IndexOf(replace, StringComparison.Ordinal) + replace.Length);
        }
    }
}