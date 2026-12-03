using UnityEngine;
using System.Collections.Generic;

public enum ColorLlave
{
    Roja,
    Amarilla,
    Azul
}

public class InventarioLlaves : MonoBehaviour
{
    private static InventarioLlaves instancia;

    public static InventarioLlaves Instancia
    {
        get
        {
            if (instancia == null)
            {
                instancia = FindFirstObjectByType<InventarioLlaves>();
                if (instancia == null)
                {
                    GameObject gestor = new GameObject("InventarioLlaves_Auto");
                    instancia = gestor.AddComponent<InventarioLlaves>();
                }
            }
            return instancia;
        }
    }

    private List<ColorLlave> llavesObtenidas = new List<ColorLlave>();

    private void Awake()
    {
        instancia = this;
        llavesObtenidas.Clear();
    }

    public void AgregarLlave(ColorLlave color)
    {
        llavesObtenidas.Add(color);
        Debug.Log("[+] Llave recogida: " + color);
    }

    public bool TieneLlave(ColorLlave color)
    {
        return llavesObtenidas.Contains(color);
    }

    public void UsarLlave(ColorLlave color)
    {
        if (llavesObtenidas.Contains(color))
        {
            llavesObtenidas.Remove(color);
            Debug.Log("[-] Llave usada: " + color);
        }
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }
}