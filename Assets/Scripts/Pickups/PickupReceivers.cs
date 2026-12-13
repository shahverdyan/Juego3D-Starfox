// Contract with A (docs/superpowers/specs/2026-12-13-f3-contrato-a-b.md §1): the ship implements these,
// pickups only call through them.
public interface IShieldReceiver { bool Restore(int amount); }
public interface ILaserReceiver  { bool UpgradeLaser(); }
public interface IBombReceiver   { bool AddBomb(); }
