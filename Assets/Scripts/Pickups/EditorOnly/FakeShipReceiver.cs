#if UNITY_EDITOR
using UnityEngine;

// Test double (edit mode only; Unity cannot add MonoBehaviours from Editor folders). Stands in for A's ship
// (PlayerHealth, PlayerWeapons) so pickup tests check the contract calls in isolation.
[AddComponentMenu("")]
public class FakeShipReceiver : MonoBehaviour, IShieldReceiver, ILaserReceiver, IBombReceiver
{
    public int restoreCalls, upgradeCalls, bombCalls, lastAmount;
    public bool result = true;

    public bool Restore(int amount)
    {
        restoreCalls++;
        lastAmount = amount;
        return result;
    }

    public bool UpgradeLaser()
    {
        upgradeCalls++;
        return result;
    }

    public bool AddBomb()
    {
        bombCalls++;
        return result;
    }
}
#endif
