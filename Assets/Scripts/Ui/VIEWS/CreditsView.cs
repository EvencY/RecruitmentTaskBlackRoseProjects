using UnityEngine;

public class CreditsView : UiView
{
    private void OnEnable()
    {
        SelectedIndex = 0;
        UpdateSelection();
    }

    protected override void InitializeViewElements()
    {
        Selectables.Clear();
        if (BackButton != null)
            Selectables.Add(BackButton);
        else
            Debug.LogError("Back button is not set in ReadMeView");
    }
}