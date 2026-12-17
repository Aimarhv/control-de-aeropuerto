using System;
using UnityEngine;

// Un personaje de Mixamo listo para usar (lo rellena el montaje)
[Serializable]
public class CharacterModel
{
    public string name;
    public GameObject prefab;    // el FBX
    public bool female;
    public float scale = 1f;     // para que mida unos 1,75 m
    public RuntimeAnimatorController controller;   // con su forma de andar (vacio = la comun)
    public float walkSpeed;      // m/s que avanza su animacion de andar (para que los pies no patinen)
}
