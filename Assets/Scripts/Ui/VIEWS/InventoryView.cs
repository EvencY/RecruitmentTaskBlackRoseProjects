using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum InventoryNavigationState
{
    SoulNavigation,
    ButtonNavigation
}

public class InventoryView : UiView
{
    [Header("Inventory Elements")] [SerializeField]
    private SoulInformation SoulItemPlaceHolder;

    [SerializeField] private Text Description;
    [SerializeField] private Text Name;
    [SerializeField] private Image Avatar;
    [SerializeField] private Button UseButton;
    [SerializeField] private Button DestroyButton;
    [SerializeField] private GridLayoutGroup gridLayoutGroup;

    [Tooltip("Normal color for interactable button")] [SerializeField]
    private Color normalInteractableButtonColor = new(1f, 1f, 1f, 1f);

    [Tooltip("Selected color for interactable text")] [SerializeField]
    private Color normalInteractableTextColor = new(0f, 0f, 0f, 1f);

    [Tooltip("Color for non-interactable button and text")] [SerializeField]
    private Color notInteractableColor = new(1f, 1f, 1f, 0.4f);

    [Header("Auto Scroll")] [SerializeField]
    private ScrollRect scrollRect;

    [SerializeField] private float scrollPadding = 50f;
    private int _firstVisibleRow = -1;
    private int _lastVisibleRow = -1;

    private RectTransform _contentParent;
    private readonly List<SoulInformation> _soulItems = new();
    private int _gridColumnCount;

    private InventoryNavigationState _currentNavigationState;
    private SoulInformation _currentSoulInformation;
    private readonly List<Button> _actionButtons = new();

    [Header("Score")] [SerializeField] private TextMeshProUGUI scoreTextInventory;
    [SerializeField] private TextMeshProUGUI scoreTextMian;


    public override void Awake()
    {
        _contentParent = (RectTransform)SoulItemPlaceHolder.transform.parent;
        base.Awake();
    }

    private void Start()
    {
        InitializeActionButtons();
        SetNavigationState(InventoryNavigationState.SoulNavigation);
    }

    private void OnEnable()
    {
        _firstVisibleRow = -1;
        _lastVisibleRow = -1;
        //Set inventory score text as active
        if (scoreTextInventory != null)
        {
            if (ScoreManager.Instance != null) ScoreManager.Instance.SetScoreTextReference(scoreTextInventory);
        }
        else
        {
            Debug.LogError("Score text is not set in InventoryView");
        }

        ClearSoulInformation();
        SetNavigationState(InventoryNavigationState.SoulNavigation);
        //_currentChosenGameObject = null;

        //Auto select item
        if (_soulItems.Count > 0)
        {
            SelectedIndex = 0;
            UpdateVisualSelectionForSouls();
            //SelectSoulByIndex(0);
        }
    }

    private void OnDisable()
    {
        _currentSoulInformation = null;
        ClearSoulInformation();
    }

    private void InitializeActionButtons()
    {
        _actionButtons.Clear();
        if (UseButton != null) _actionButtons.Add(UseButton);
        if (DestroyButton != null) _actionButtons.Add(DestroyButton);
    }

    public void SoulItem_OnClick(SoulInformation soulInformation)
    {
        var clickedIndex = _soulItems.IndexOf(soulInformation);
        if (clickedIndex >= 0)
        {
            SelectedIndex = clickedIndex;
            UpdateVisualSelectionForSouls();
        }
    }


    #region Soul Methods

    private void CantUseCurrentSoul()
    {
        var popUpInfo = new PopUpInformation
        {
            DisableOnConfirm = true,
            UseOneButton = true,
            Header = "CAN'T USE",
            Message = "THIS SOUL CANNOT BE USED IN THIS LOCALIZATION"
        };
        GUIController.Instance.ShowPopUpMessage(popUpInfo);
    }

    private void UseCurrentSoul(bool canUse)
    {
        if (!canUse)
        {
            CantUseCurrentSoul();
        }
        else
        {
            if (ScoreManager.Instance != null && _currentSoulInformation != null)
                ScoreManager.Instance.OnSoulUsed(_currentSoulInformation.soulItem);

            RemoveSoulFromInventory(_currentSoulInformation);
            ReturnToSoulNavigation();
        }
    }

    private void ReorganizeVisualLayout()
    {
        //Reorder visual elements
        for (var i = 0; i < _soulItems.Count; i++)
            if (_soulItems[i] != null && _soulItems[i].gameObject != null)
                _soulItems[i].transform.SetSiblingIndex(i);
    }

    private void CleanupSoulsList()
    {
        //Remove null or destroyed objects from the list
        for (var i = _soulItems.Count - 1; i >= 0; i--)
            if (_soulItems[i] == null || _soulItems[i].gameObject == null)
                _soulItems.RemoveAt(i);

        Debug.Log($"[DEBUG_LOG] CleanupSoulsList() - Number of available souls: {_soulItems.Count}");
        ReorganizeVisualLayout();
    }

    private void DestroyCurrentSoul()
    {
        RemoveSoulFromInventory(_currentSoulInformation);
        ReturnToSoulNavigation();
    }

    private void RemoveSoulFromInventory(SoulInformation soulToRemove)
    {
        if (soulToRemove == null) return;

        var removalIndex = _soulItems.IndexOf(soulToRemove);
        if (removalIndex < 0) return;

        if (soulToRemove.soulItem != null) SoulController.Instance.Souls.Remove(soulToRemove.soulItem);
        _soulItems.Remove(soulToRemove);

        //Destroy immediately
        if (soulToRemove.gameObject != null) DestroyImmediate(soulToRemove.gameObject);

        ReorganizeVisualLayout();

        //Adjust selection
        if (_soulItems.Count > 0)
            SelectedIndex = Mathf.Clamp(removalIndex, 0, _soulItems.Count - 1);
        else
            SelectedIndex = -1;

        Debug.Log($"[DEBUG_LOG] RemoveSoulFromInventory() - Number of available souls: {_soulItems.Count}");
    }

    private void ClearSoulInformation()
    {
        Description.text = "";
        Name.text = "";
        Avatar.sprite = null;
        SetupUseButton(false);
        SetupDestroyButton(false);
        _currentSoulInformation = null;
        SelectedIndex = -1;

        UpdateVisualSelectionForSouls();
    }

    #endregion

    #region Setup

    private void SetupButtonNavigation()
    {
        Selectables.Clear();

        foreach (var button in _actionButtons)
            if (button.gameObject.activeInHierarchy && button.IsInteractable())
                Selectables.Add(button);

        if (Selectables.Count > 0)
        {
            SelectedIndex = 0;
            UpdateSelection();
        }
    }

    private void SetupSoulInformation(SoulItem soulItem)
    {
        Description.text = soulItem.Description;
        Name.text = soulItem.Name;
        Avatar.sprite = soulItem.Avatar;
        SetupUseButton(soulItem.CanBeUsed);
        SetupDestroyButton(soulItem.CanBeDestroyed);
    }

    private void SetupUseButton(bool active)
    {
        UseButton.onClick.RemoveAllListeners();
        if (active)
        {
            var isInCorrectLocalization =
                GameControlller.Instance.IsCurrentLocalization(_currentSoulInformation.soulItem.UsableInLocalization);
            var popUpInfo = new PopUpInformation
            {
                DisableOnConfirm = isInCorrectLocalization,
                UseOneButton = false,
                Header = "USE ITEM",
                Message = "Are you sure you want to USE: " + _currentSoulInformation.soulItem.Name + " ?",
                Confirm_OnClick = () => UseCurrentSoul(isInCorrectLocalization)
            };
            UseButton.onClick.AddListener(() => GUIController.Instance.ShowPopUpMessage(popUpInfo));
            if (!isInCorrectLocalization)
            {
                UseButton.interactable = false;
                InteractableButtonVisuals(UseButton, false);
            }
            else
            {
                UseButton.interactable = true;
                InteractableButtonVisuals(UseButton, true);
            }
        }

        UseButton.gameObject.SetActive(active);
    }

    private void SetupDestroyButton(bool active)
    {
        DestroyButton.onClick.RemoveAllListeners();
        if (active)
        {
            var popUpInfo = new PopUpInformation
            {
                DisableOnConfirm = true,
                UseOneButton = false,
                Header = "DESTROY ITEM",
                Message = "Are you sure you want to DESTROY: " + Name.text + " ?",
                Confirm_OnClick = () => DestroyCurrentSoul()
            };
            DestroyButton.onClick.AddListener(() => GUIController.Instance.ShowPopUpMessage(popUpInfo));
        }

        DestroyButton.gameObject.SetActive(active);
    }

    #endregion

    #region Override Methods

    protected override void InitializeViewElements()
    {
        _soulItems.Clear();

        for (int i = 0, j = SoulController.Instance.Souls.Count; i < j; i++)
        {
            var newSoul = Instantiate(SoulItemPlaceHolder.gameObject, _contentParent).GetComponent<SoulInformation>();
            newSoul.SetSoulItem(SoulController.Instance.Souls[i], () => SoulItem_OnClick(newSoul));
            _soulItems.Add(newSoul);
        }

        SoulItemPlaceHolder.gameObject.SetActive(false);

        if (gridLayoutGroup != null)
        {
            if (gridLayoutGroup.constraint == GridLayoutGroup.Constraint.FixedColumnCount)
                _gridColumnCount = gridLayoutGroup.constraintCount;
        }
        else
        {
            Debug.LogError("Grid layout group is not set in InventoryView");
        }
    }

    public override void HandleConfirmInput()
    {
        switch (_currentNavigationState)
        {
            case InventoryNavigationState.SoulNavigation:
                HandleSoulConfirm();
                break;
            case InventoryNavigationState.ButtonNavigation:
                HandleButtonConfirm();
                break;
        }
    }

    public override void HandleCloseInput()
    {
        switch (_currentNavigationState)
        {
            case InventoryNavigationState.SoulNavigation:
                //DisableView();
                if (ScoreManager.Instance != null) ScoreManager.Instance.SetScoreTextReference(scoreTextMian);

                var backButton = GetBackButton();
                if (backButton != null)
                    backButton.onClick.Invoke();
                break;
            case InventoryNavigationState.ButtonNavigation:
                ReturnToSoulNavigation();
                break;
        }
    }

    public override void HandleNavigationInput(Vector2 navigationInput)
    {
        var usingLeftStick = IsUsingGamepadsLeftStick();

        //Prevent fast navigation
        if (usingLeftStick && Time.unscaledTime - LastNavigationTime < navigationCooldown) return;

        switch (_currentNavigationState)
        {
            case InventoryNavigationState.SoulNavigation:
                HandleSoulNavigation(navigationInput);
                break;

            case InventoryNavigationState.ButtonNavigation:
                HandleButtonNavigation(navigationInput);
                break;
        }
    }

    #endregion

    #region Navigate & Actions

    private void SetNavigationState(InventoryNavigationState state)
    {
        _currentNavigationState = state;
        switch (state)
        {
            case InventoryNavigationState.SoulNavigation:
                //NavigationSettings(true, true);
                Selectables.Clear();
                SelectedIndex = 0;
                UpdateVisualSelectionForSouls();
                break;
            case InventoryNavigationState.ButtonNavigation:
                //NavigationSettings(false, true);
                SelectedIndex = -1;
                SetupButtonNavigation();
                break;
        }
    }

    private void HandleSoulNavigation(Vector2 navigationInput)
    {
        //Cleanup list to prevent navigation gaps
        CleanupSoulsList();

        if (_soulItems.Count == 0) return;

        var usingLeftStick = IsUsingGamepadsLeftStick();

        //Prevent fast navigation
        if (usingLeftStick && Time.unscaledTime - LastNavigationTime < navigationCooldown) return;

        LastNavigationTime = Time.unscaledTime;

        Debug.Log($"[DEBUG_LOG] HandleSoulNavigation - Number of available souls: {_soulItems.Count}");

        //Vertical nav
        if (Mathf.Abs(navigationInput.y) > 0.5f)
        {
            if (navigationInput.y > 0)
                NavigateSoulsUp();
            else
                NavigateSoulsDown();
        }

        //Horizontal nav
        if (Mathf.Abs(navigationInput.x) > 0.5f)
        {
            if (navigationInput.x > 0)
                NavigateSoulsRight();
            else
                NavigateSoulsLeft();
        }
    }

    private void NavigateSoulsUp()
    {
        if (SelectedIndex > 0)
        {
            //Go to the previous row or first item
            var newIndex = Mathf.Max(SelectedIndex - _gridColumnCount, 0);
            SelectedIndex = newIndex;
            UpdateVisualSelectionForSouls();
        }
    }

    private void NavigateSoulsDown()
    {
        if (SelectedIndex < _soulItems.Count - 1)
        {
            //Go to the next row or last item
            var newIndex = Mathf.Min(SelectedIndex + _gridColumnCount, _soulItems.Count - 1);
            SelectedIndex = newIndex;
            UpdateVisualSelectionForSouls();
        }
    }

    private void NavigateSoulsRight()
    {
        if (SelectedIndex < _soulItems.Count - 1)
        {
            SelectedIndex++;
            UpdateVisualSelectionForSouls();
        }
    }

    private void NavigateSoulsLeft()
    {
        if (SelectedIndex > 0)
        {
            SelectedIndex--;
            UpdateVisualSelectionForSouls();
        }
    }

    private void HandleSoulConfirm()
    {
        if (SelectedIndex >= 0 && SelectedIndex < _soulItems.Count)
        {
            _currentSoulInformation = _soulItems[SelectedIndex];
            SetupSoulInformation(_currentSoulInformation.soulItem);
            SetNavigationState(InventoryNavigationState.ButtonNavigation);
        }
    }

    private void HandleButtonNavigation(Vector2 navigationInput)
    {
        if (Selectables.Count == 0) return;

        if (Mathf.Abs(navigationInput.x) > 0.5f)
        {
            LastNavigationTime = Time.unscaledTime;
            if (navigationInput.x > 0)
                NavigateDown();
            else
                NavigateUp();

            UpdateSelection();
        }
    }

    private void HandleButtonConfirm()
    {
        if (SelectedIndex < 0)
        {
            Debug.Log("[DEBUG_LOG] There's no valid buttons (don't perform confirm action)");
            return;
        }

        if (SelectedIndex < Selectables.Count)
        {
            var selectedButton = Selectables[SelectedIndex] as Button;
            if (selectedButton != null && selectedButton.IsInteractable())
                selectedButton.onClick.Invoke();
            else
                Debug.LogError("[DEBUG_LOG] Selected button is null or not a Button component");
        }
        else
        {
            Debug.LogError($"[DEBUG_LOG] Invalid SelectedIndex: {SelectedIndex}");
        }
    }

    private void ReturnToSoulNavigation()
    {
        _currentSoulInformation = null;
        ClearSoulInformation();
        SetNavigationState(InventoryNavigationState.SoulNavigation);
    }

    #endregion

    #region Helper Methods

    private void UpdateVisualSelectionForSouls()
    {
        for (var i = 0; i < _soulItems.Count; i++)
            if (_soulItems[i] != null && _soulItems[i].gameObject != null)
                if (SelectedIndex == i)
                    _soulItems[i].BackgroundImage.color = selectedColor;
                else
                    _soulItems[i].BackgroundImage.color = normalColor;

        ScrollToSelectedSoul();
    }

    private void InteractableButtonVisuals(Button button, bool isInteractible)
    {
        //Change the frame color of the selected button
        var backgroundTransform = button.transform.Find("Background");
        if (backgroundTransform != null)
        {
            var backgroundImage = backgroundTransform.GetComponent<Image>();
            if (backgroundImage != null)
            {
                if (isInteractible)
                    backgroundImage.color = normalInteractableButtonColor;
                else
                    backgroundImage.color = notInteractableColor;
            }
            else
            {
                Debug.LogError(
                    $"{button.name} Background doesn't have an Image component.");
            }
        }
        else
        {
            Debug.LogError($"{button.name} doesn't have a Background GameObject.");
        }

        var textTransform = button.transform.Find("Text");
        if (textTransform != null)
        {
            var text = textTransform.GetComponent<Text>();
            if (text != null)
                if (isInteractible)
                    text.color = normalInteractableTextColor;
                else
                    text.color = notInteractableColor;
            else
                Debug.LogError($"{button.name} doesn't have a Text GameObject.");
        }
    }

    private void ScrollToSelectedSoul()
    {
        if (scrollRect == null || SelectedIndex < 0 || SelectedIndex >= _soulItems.Count) return;

        if (_soulItems[SelectedIndex] == null)
            return;

        var selectedSoulRect = _soulItems[SelectedIndex].GetComponent<RectTransform>();

        if (selectedSoulRect == null) return;

        Canvas.ForceUpdateCanvases();
        EnsureItemVisible(selectedSoulRect);
    }

    private void EnsureItemVisible(RectTransform itemRect)
    {
        //No need for scrolling if all items can be displayed
        var maxVisibleItems = 12; //3 columns, 4 rows
        if (_soulItems.Count <= maxVisibleItems) return;

        var content = scrollRect.content;

        if (content == null) return;
        Canvas.ForceUpdateCanvases();

        var itemIndex = SelectedIndex;
        if (itemIndex < 0 || itemIndex >= _soulItems.Count) return;

        var selectedRow = itemIndex / _gridColumnCount;
        var totalRows = Mathf.CeilToInt((float)_soulItems.Count / _gridColumnCount);
        var visibleRows = maxVisibleItems / _gridColumnCount;

        //Scroll only if we have more rows than can be displayed
        if (totalRows <= visibleRows) return;

        //Set default values for the first time
        if (_firstVisibleRow < 0)
        {
            _firstVisibleRow = 0;
            _lastVisibleRow = visibleRows - 1;
        }

        var cellSize = gridLayoutGroup.cellSize;
        var spacing = gridLayoutGroup.spacing;
        var rowHeight = cellSize.y + spacing.y;

        var scrollDelta = 0f;

        //Calculate scrollDelta if the selected row is beyond visible
        if (selectedRow < _firstVisibleRow)
        {
            var rowsToScroll = _firstVisibleRow - selectedRow;
            scrollDelta = -rowsToScroll * rowHeight;
            _firstVisibleRow = selectedRow;
            _lastVisibleRow = _firstVisibleRow + visibleRows - 1;
        }
        else if (selectedRow > _lastVisibleRow)
        {
            var rowsToScroll = selectedRow - _lastVisibleRow;
            scrollDelta = rowsToScroll * rowHeight;
            _lastVisibleRow = selectedRow;
            _firstVisibleRow = _lastVisibleRow - visibleRows + 1;
        }


        //Add scroll
        if (Mathf.Abs(scrollDelta) > 0.1f)
        {
            var newPosition = content.anchoredPosition;
            newPosition.y += scrollDelta;
            content.anchoredPosition = newPosition;
        }
    }

    #endregion
}