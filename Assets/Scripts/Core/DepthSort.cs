using UnityEngine;

public static class DepthSort
{
    public static int Order(float feetY) => 2000 - Mathf.RoundToInt(feetY * 20f);
}
