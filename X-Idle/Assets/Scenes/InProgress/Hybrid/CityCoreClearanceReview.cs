using UnityEngine;

// The standard start/built switch still owns all vacant objects. Clearance
// changes only lot 08 while the other six standard lots remain vacant.
public sealed class CityCoreClearanceReview : MonoBehaviour
{
    public GameObject[] blocked;
    public GameObject cleared;

    public void SetCleared(bool value)
    {
        foreach (var item in blocked) item.SetActive(!value);
        cleared.SetActive(value);
    }
}