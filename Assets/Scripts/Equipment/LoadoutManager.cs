using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class LoadoutManager
{
    private readonly List<BallDefiner> balls = new();
    private readonly List<PlateDefiner> plates = new();
    private readonly LoadoutSaveData saved;
    public BallDefiner Ball => balls.Find(b => b.ballId == saved.selectedBallId) ?? balls[0];
    public PlateDefiner Plate => plates.Find(p => p.plateId == saved.selectedPlateId) ?? plates[0];

    public LoadoutManager()
    {
        var db = Resources.Load<EquipmentDatabase>("EquipmentDatabase");
        if (!db) throw new InvalidOperationException("Missing Resources/EquipmentDatabase");
        var data = SaveManager.Current;
        saved = data.loadout;
        foreach (var b in db.balls)
        {
            if (!b || !b.prefab || !b.skill || string.IsNullOrWhiteSpace(b.ballId) ||
                !b.prefab.GetComponent<Rigidbody>() || !b.prefab.GetComponent<RollingBallAgent>()) continue;
            if (balls.Exists(item => item.ballId == b.ballId)) continue;
            if (balls.Count == 0 || b.availableAtStart || data.collection.unlockedBalls.Contains(b.ballId))
                balls.Add(b);
        }
        foreach (var p in db.plates)
        {
            if (!p || !p.prefab || string.IsNullOrWhiteSpace(p.plateId)) continue;
            if (plates.Exists(item => item.plateId == p.plateId)) continue;
            if (plates.Count == 0 || p.availableAtStart || data.collection.unlockedPlates.Contains(p.plateId))
                plates.Add(p);
        }
        if (balls.Count == 0 || plates.Count == 0)
            throw new InvalidOperationException("EquipmentDatabase needs a valid ball and plate.");
    }

    public void CycleBall()
    {
        saved.selectedBallId = balls[(balls.IndexOf(Ball) + 1) % balls.Count].ballId;
        SaveManager.Save();
    }

    public void CyclePlate()
    {
        saved.selectedPlateId = plates[(plates.IndexOf(Plate) + 1) % plates.Count].plateId;
        SaveManager.Save();
    }
}
