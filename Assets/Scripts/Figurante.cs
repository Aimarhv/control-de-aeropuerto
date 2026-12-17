using System.Collections;
using UnityEngine;

// Gente de fondo de la terminal (no pasan por tu control):
//  - Sentados en la sala de espera (con la animacion de estar sentado).
//  - Paseando por delante del ventanal con su equipaje, parandose de vez en cuando.
// Usan los mismos personajes de Mixamo que los pasajeros. Sin personajes, no salen.
[RequireComponent(typeof(Person))]
public class Figurante : MonoBehaviour
{
    public bool seated;            // sentado (si no, pasea)
    public Vector3[] route;        // por donde pasea (ida y vuelta)
    public int pick = -1;          // que personaje es (-1 = al azar)

    Person person;

    IEnumerator Start()
    {
        person = GetComponent<Person>();
        yield return null;                       // la partida ya ha preparado los personajes
        var g = SecurityGame.Instance;
        if (g == null || g.models == null || g.models.Length == 0 || g.modelController == null) { gameObject.SetActive(false); yield break; }
        var m = g.models[pick >= 0 ? pick % g.models.Length : Random.Range(0, g.models.Length)];

        if (seated)
        {
            if (g.staffAgentCtrl == null) { gameObject.SetActive(false); yield break; }
            person.Seated = true;
            person.SetModel(m, g.staffAgentCtrl);     // la animacion de estar sentado
            yield break;
        }

        person.SetModel(m, g.modelController);
        person.SetBag(Random.Range(0, 4), Color.HSVToRGB(Random.value, Random.Range(0.2f, 0.6f), Random.Range(0.15f, 0.6f)));
        if (route == null || route.Length < 2) yield break;

        // Empieza en un punto al azar del camino y va y viene
        int i = Random.Range(0, route.Length);
        int dir = Random.value < 0.5f ? 1 : -1;
        transform.position = route[i];
        float speed = Random.Range(1.05f, 1.45f);
        while (true)
        {
            int next = i + dir;
            if (next < 0 || next >= route.Length) { dir = -dir; next = i + dir; }
            yield return person.WalkTo(new[] { route[next] }, speed);
            i = next;
            if (Random.value < 0.3f) yield return new WaitForSeconds(Random.Range(1.5f, 6f));   // se para (mira el panel, el movil...)
        }
    }
}
