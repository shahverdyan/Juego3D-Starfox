// Project physics layers (ProjectSettings/TagManager), named once. LayersTests keeps them in sync with Unity.
public static class Layers
{
    public const int Default = 0, Player = 6, Hazard = 7, Enemy = 8, EnemyShot = 9, Pickup = 10;

    public static int Mask(params int[] layers)
    {
        int mask = 0;
        foreach (int layer in layers) mask |= 1 << layer;
        return mask;
    }
}
