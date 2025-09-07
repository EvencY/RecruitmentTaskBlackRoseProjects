using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public abstract class UiView : MonoBehaviour
{
    [Header("Navigation Settings")]
    [Tooltip("Time needed to pass between navigation inputs (prevents fast gamepad navigation)")]
    [SerializeField]
    protected float navigationCooldown = 0.2f;

    [SerializeField] [Tooltip("Color for indicating that object IS NOT selected")]
    protected Color normalColor = Color.white;

    [SerializeField] [Tooltip("Color for indicating that object IS selected")]
    protected Color selectedColor = Color.gray;

    [Header("UI VIEW elements")] [SerializeField]
    private bool UnpauseOnClose;

    [SerializeField] private bool CloseOnNewView = true;

    [Tooltip("Button that will be used to close the view")] [SerializeField]
    protected Button BackButton;

    [Header("References")] [SerializeField]
    protected EventSystem eventSystem;

    [SerializeField] protected InputManager inputManager;


    //Navigation
    protected bool IsVerticalNavigationAllowed;
    protected bool IsHorizontalNavigationAllowed;
    protected int SelectedIndex;
    protected float LastNavigationTime;

    //List of selectable UI elements for navigation
    protected readonly List<Selectable> Selectables = new();
    private UiView _parentView;

    public virtual void Awake()
    {
        BackButton.onClick.AddListener(() => DisableView_OnClick(this));

        if (eventSystem == null) eventSystem = FindFirstObjectByType<EventSystem>();

        if (inputManager == null) inputManager = FindFirstObjectByType<InputManager>();

        if (eventSystem == null) Debug.LogError("Event system is not set in UiView.");
        if (inputManager == null) Debug.LogError("Input manager is not set in UiView.");


        BackButton = GetBackButton();
        InitializeViewElements();
        //NavigationSettings();
    }

    public void ActiveView_OnClick(UiView viewToActive)
    {
        viewToActive.SetParentView(this);
        viewToActive.ActiveView();
        ActiveView(!CloseOnNewView);
    }

    private void DisableView_OnClick(UiView viewToDisable)
    {
        viewToDisable.DisableView();
    }

    public void DestroyView_OnClick(UiView viewToDisable)
    {
        viewToDisable.DestroyView();
    }

    public void SetParentView(UiView parentView)
    {
        _parentView = parentView;
    }

    public void ActiveView(bool active)
    {
        gameObject.SetActive(active);
    }

    public void ActiveView(Action onBackButtonAction = null)
    {
        if (onBackButtonAction != null)
        {
            BackButton.onClick.RemoveAllListeners();
            BackButton.onClick.AddListener(() => DisableView_OnClick(this));
            BackButton.onClick.AddListener(() => onBackButtonAction());
        }

        if (!gameObject.activeSelf) ActiveView(true);
    }

    public void DisableView()
    {
        if (_parentView != null)
        {
            _parentView.ActiveView();

            if (inputManager != null)
            {
                if (_parentView is InventoryView)
                    inputManager.EnableInventoryControls();
                else
                    inputManager.EnableUIControls();
            }
        }
        else
        {
            //If no parent view, checl if we should return to player controls
            if (UnpauseOnClose)
            {
                GameControlller.Instance.IsPaused = false;
                if (inputManager != null) inputManager.EnablePlayerControls();
            }
        }

        ActiveView(false);
    }

    public void DestroyView()
    {
        if (_parentView != null)
        {
            _parentView.ActiveView();

            if (inputManager != null)
            {
                if (_parentView is InventoryView)
                    inputManager.EnableInventoryControls();
                else
                    inputManager.EnableUIControls();
            }
        }
        else
        {
            //If no parent view and unpause on close, return to player controls
            if (UnpauseOnClose && inputManager != null)
            {
                GameControlller.Instance.IsPaused = false;
                inputManager.EnablePlayerControls();
            }
        }

        Destroy(gameObject);
    }

    public void DisableBackButton()
    {
        BackButton.gameObject.SetActive(false);
    }

    public Button GetBackButton()
    {
        return BackButton;
    }

    #region Virtual and Abstract Methods

    public virtual void HandleConfirmInput()
    {
        if (SelectedIndex >= 0 && SelectedIndex < Selectables.Count)
        {
            var selectedButton = Selectables[SelectedIndex] as Button;
            if (selectedButton != null)
            {
                if (eventSystem != null)
                    eventSystem.SetSelectedGameObject(selectedButton.gameObject);
                else
                    Debug.LogError("Event system is not set.");

                selectedButton.onClick.Invoke();
            }
        }
    }

    public virtual void HandleCloseInput()
    {
        BackButton.onClick.Invoke();
        DisableView();
    }

    public virtual void HandleNavigationInput(Vector2 navigationInput)
    {
        var usingLeftStick = IsUsingGamepadsLeftStick();

        //Prevent fast navigation (only when using gamepad's left stick)
        if (usingLeftStick && Time.unscaledTime - LastNavigationTime < navigationCooldown) return;

        if (Selectables.Count == 0) return;

        if (Mathf.Abs(navigationInput.y) > 0.5f)
        {
            LastNavigationTime = Time.unscaledTime;
            if (navigationInput.y > 0)
                NavigateUp();
            else
                NavigateDown();

            if (SelectedIndex >= 0 && SelectedIndex < Selectables.Count && eventSystem != null)
                eventSystem.SetSelectedGameObject(Selectables[SelectedIndex].gameObject);
            UpdateSelection();
        }
    }

    protected virtual void NavigateUp()
    {
        if (SelectedIndex > 0)
            SelectedIndex--;
        else
            SelectedIndex = Selectables.Count - 1;

        UpdateSelection();
    }

    protected virtual void NavigateDown()
    {
        if (SelectedIndex < Selectables.Count - 1)
            SelectedIndex++;
        else
            SelectedIndex = 0;

        UpdateSelection();
    }

    protected virtual void UpdateSelection()
    {
        for (var i = 0; i < Selectables.Count; i++)
            if (Selectables[i] != null)
                UpdateSelectionVisual(Selectables[i], i);
    }

    protected virtual void UpdateSelectionVisual(Selectable selectable, int index)
    {
        //Only update visuals for objects of Button type
        if (selectable is not Button) return;

        //Change the frame color of the selected button
        var backgroundTransform = selectable.transform.Find("Background");
        if (backgroundTransform != null)
        {
            var backgroundImage = backgroundTransform.GetComponent<Image>();
            if (backgroundImage != null)
            {
                if (index == SelectedIndex)
                    backgroundImage.color = selectedColor;
                else
                    backgroundImage.color = normalColor;
            }
            else
            {
                Debug.LogError(
                    $"{selectable.name} Background doesn't have an Image component.");
            }
        }
        else
        {
            Debug.LogError($"{selectable.name} doesn't have a Background GameObject.");
        }
    }

    protected abstract void InitializeViewElements();

    #endregion

    #region Helper Methods

    protected bool IsUsingGamepadsLeftStick()
    {
        var gamepad = Gamepad.current;
        var usingLeftStick = false;

        if (gamepad != null)
        {
            var leftStickValue = gamepad.leftStick.ReadValue();
            usingLeftStick = leftStickValue.magnitude > 0.5f;
        }

        return usingLeftStick;
    }

    protected void NavigationSettings(bool isVerticalNavigationAllowed = false,
        bool isHorizontalNavigationAllowed = false)
    {
        IsVerticalNavigationAllowed = isVerticalNavigationAllowed;
        IsHorizontalNavigationAllowed = isHorizontalNavigationAllowed;
    }

    #endregion
}