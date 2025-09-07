using System.Collections.Generic;
using UnityEngine;

public class SoulController : MonoBehaviour
{
    #region Singleton

    private static SoulController _instance;

    public static SoulController Instance
    {
        get
        {
            if (_instance == null) _instance = FindFirstObjectByType<SoulController>();
            return _instance;
        }
        set => _instance = value;
    }

    private void Awake()
    {
        Instance = this;
    }

    #endregion

    public List<SoulItem> Souls;
}