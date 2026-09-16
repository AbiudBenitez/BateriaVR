using UnityEngine;

public sealed class CuboQueGira : MonoBehaviour
{
    [SerializeField] float gradosPorSegundo = 45f;

    void Update() => transform.Rotate(Vector3.up, gradosPorSegundo * Time.deltaTime);
}