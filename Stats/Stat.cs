using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Stat", menuName = "ScriptableObjects/Stat", order = 1)]
public class Stat : ScriptableObject
{
    public string DisplayName { get { return displayName; } }
    public Sprite Icon { get { return icon; } }
    public bool IsHigherBetter { get { return isHigherBetter; } }
    public float MinValue { get { return minValue; } }
    public float MaxValue { get { return maxValue; } }
    public bool IsDate { get { return isDate; } }

    [SerializeField] public string displayName;
    [SerializeField] public Sprite icon;
    [SerializeField] public bool isHigherBetter = true;
    [SerializeField] public float minValue = 0f;
    [SerializeField] public float maxValue = 100f;
    [SerializeField] public bool isDate = false;
}
