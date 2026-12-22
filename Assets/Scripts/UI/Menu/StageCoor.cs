using System.Collections.Generic;
using UnityEngine;

public class StageCoor : MonoBehaviour
{
    [SerializeField] internal StageDefiner stage;
    [SerializeField, HideInInspector] internal List<StageCoor> next = new();

    public StageDefiner Stage => stage;
    public IReadOnlyList<StageCoor> Next => next;
}
