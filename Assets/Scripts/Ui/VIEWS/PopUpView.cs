using System;
using UnityEngine;
using UnityEngine.UI;

public class PopUpView : UiView
{
    public GameObject PopUpScreenBlocker;
    [Header("Pop Up Elements")] public Text LabelText;
    public Text MessageText;
    public Button YesButton;

    public override void Awake()
    {
        base.Awake();
        InitializeViewElements();
    }

    private void Start()
    {
        //NavigationSettings(false, true);
    }

    private void OnEnable()
    {
        GUIController.Instance.ActiveScreenBlocker(true, this);
        SelectedIndex = 0;
        UpdateSelection();
    }

    private void OnDisable()
    {
        GUIController.Instance.ActiveScreenBlocker(false, this);
    }

    #region Override Methods

    protected override void InitializeViewElements()
    {
        BackButton.onClick.AddListener(() => DestroyView_OnClick(this));

        Selectables.Clear();

        if (BackButton != null)
            Selectables.Add(BackButton);
        else
            Debug.LogError("Back button is not set in ReadMeView");

        if (YesButton != null)
            Selectables.Add(YesButton);
        else
            Debug.LogError("Back button is not set in ReadMeView");
    }

    public override void HandleNavigationInput(Vector2 navigationInput)
    {
        var usingLeftStick = IsUsingGamepadsLeftStick();

        //Prevent fast navigation (only when using gamepad's left stick)
        if (usingLeftStick && Time.unscaledTime - LastNavigationTime < navigationCooldown) return;

        if (Selectables.Count == 0) return;

        if (Mathf.Abs(navigationInput.x) > 0.5f)
        {
            LastNavigationTime = Time.unscaledTime;
            if (navigationInput.x > 0)
                //Navigate PREVIOUS
                NavigateUp();
            else
                //Navigate NEXT
                NavigateDown();

            if (SelectedIndex >= 0 && SelectedIndex < Selectables.Count && eventSystem != null)
                eventSystem.SetSelectedGameObject(Selectables[SelectedIndex].gameObject);
            UpdateSelection();
        }
    }

    public override void HandleCloseInput()
    {
        var backButton = GetBackButton();
        if (backButton != null) backButton.onClick.Invoke();
        else DestroyView();
    }

    #endregion

    #region Popup Methods

    public void ActivePopUpView(PopUpInformation popUpInfo)
    {
        ClearPopUp();
        LabelText.text = popUpInfo.Header;
        MessageText.text = popUpInfo.Message;

        if (popUpInfo.UseOneButton)
        {
            DisableBackButton();
            YesButton.GetComponentInChildren<Text>().text = "OK";
        }

        if (popUpInfo.Confirm_OnClick != null) YesButton.onClick.AddListener(() => popUpInfo.Confirm_OnClick());

        if (popUpInfo.DisableOnConfirm) YesButton.onClick.AddListener(() => DestroyView());

        ActiveView();
    }

    private void ClearPopUp()
    {
        LabelText.text = "";
        MessageText.text = "";
        YesButton.onClick.RemoveAllListeners();
    }

    #endregion
}

public struct PopUpInformation
{
    public bool UseOneButton;
    public bool DisableOnConfirm;
    public string Header;
    public string Message;
    public Action Confirm_OnClick;
}