using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerDamSender : DamageSender
{
    [Header("Player DamSender")]
    [SerializeField] protected PolygonCollider2D collide;
    public PolygonCollider2D Collide => collide;

    protected override void Start()
    {
        base.Start();
        this.damage = LostTreasureSceneHelper.GetSwordDamageForCurrentScene();
    }

    protected override void SendToTransform(Transform collider)
    {
        int hpBefore = -1;
        DamageReceiver receiver = collider.GetComponent<DamageReceiver>();
        if (receiver != null) hpBefore = receiver.Hp;

        base.SendToTransform(collider);

        if (receiver != null && receiver.Hp < hpBefore)
        {
            CombatFeedbackVfx.SpawnSlashImpact(collider.position);
        }
    }

    protected override void LoadComponent()
    {
        base.LoadComponent();
        this.LoadCollider();
    }
    protected void LoadCollider()
    {
        if (this.collide != null) return;
        this.collide = GetComponent<PolygonCollider2D>();
        this.collide.isTrigger = true;
    }
}
