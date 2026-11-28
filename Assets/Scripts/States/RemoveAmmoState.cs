using UnityEngine;

/// <summary>
/// Entered after buying "Remove one box" in the shop: the ammo view opens in
/// removal mode, the clicked box is removed and the shop comes back.
/// </summary>
public class RemoveAmmoState : GameState
{
    public RemoveAmmoState(GameStateManager manager) : base(manager) { }

    public override void Enter()
    {
        Time.timeScale = 0f;
        if (Manager.ammoView != null) Manager.ammoView.OpenRemoveMode(OnBoxPicked);
    }

    void OnBoxPicked(int index)
    {
        Manager.ammoView.magazine.RemoveAt(index);
        Manager.ChangeState(new ShopState(Manager, freshVisit: false));
    }

    public override void Exit()
    {
        if (Manager.ammoView != null) Manager.ammoView.Close();
    }
}
