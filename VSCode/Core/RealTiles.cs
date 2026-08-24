using System;
using System.Reflection;
using Monocle;
using TowerFall;

namespace TFModFortRiseShift
{
  /// <summary>
  /// Fait repeindre au JEU ses propres tuiles, apres qu'un pan a bouge.
  ///
  /// **Le decor du niveau est peint UNE FOIS au chargement.** La grille de collision et
  /// la planche de tuiles sont deux choses separees : ecrire dans la premiere deplace ce
  /// qui arrete les fleches, sans rien changer a ce qu'on voit. C'est pour cela que les
  /// pans se dessinaient eux-memes, en rectangles - et cela se voyait, parce qu'un
  /// rectangle plat n'a ni l'usure, ni les bords, ni les jointures des tuiles d'a cote.
  ///
  /// **Le jeu sait pourtant le faire.** LevelTiles garde ses cases dans un tableau et
  /// possede de quoi les relire : on lui rend un tableau a jour, il repeint. Et il
  /// repeint AVEC SA PROPRE LOGIQUE - le choix de la tuile depend des voisines, donc un
  /// pan deplace prend les bords, les coins et les jointures de l'endroit ou il arrive.
  /// Aucun dessin a la main n'aurait donne cela.
  ///
  /// **Tout passe par la reflexion, et par une garde.** Ces deux membres appartiennent au
  /// correctif de FortRise et non a l'API publique du jeu : une version qui les
  /// renommerait ferait taire la repeinte, pas tomber le mode. On retombe alors sur des
  /// pans invisibles, ce qui est mauvais mais jouable - alors qu'une exception a chaque
  /// deplacement emporterait la manche.
  /// </summary>
  internal static class RealTiles
  {
    private static bool probed;
    private static MethodInfo replace;
    private static MethodInfo reload;
    private static FieldInfo overwrite;

    private static void Probe(object tiles)
    {
      if (probed)
      {
        return;
      }

      probed = true;

      try
      {
        Type type = tiles.GetType();

        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        replace = type.GetMethod("Replace", Any);
        reload = type.GetMethod("ReloadTiles", Any);
        overwrite = type.GetField("overwriteData", Any);

        if (replace == null || reload == null)
        {
          Logger.Info("[Shift] repeinte indisponible : Replace ou ReloadTiles absents "
              + "de LevelTiles. Les pans resteront invisibles.");
        }
      }
      catch (Exception e)
      {
        Logger.Info("[Shift] repeinte indisponible : " + e.Message);
      }
    }

    /// <summary>Vrai quand le jeu accepte de repeindre.</summary>
    public static bool Works => replace != null && reload != null;

    /// <summary>
    /// Rend au niveau une carte de solidite conforme a sa grille, puis lui fait
    /// repeindre ses tuiles.
    ///
    /// La grille est la source de verite : ce sont les pans qui l'ecrivent, et
    /// LevelTiles garde de son cote un tableau qui ne la suit pas. On recopie donc l'une
    /// dans l'autre plutot que d'entretenir deux etats en parallele - deux etats qui
    /// divergent sont exactement ce qui produisait un decor faux.
    /// </summary>
    public static void Repaint(Level level)
    {
      LevelTiles tiles = level?.Tiles;
      Grid grid = tiles?.Grid;

      if (tiles == null || grid == null)
      {
        return;
      }

      Probe(tiles);

      if (!Works)
      {
        return;
      }

      try
      {
        var bits = new bool[grid.CellsX, grid.CellsY];

        for (int x = 0; x < grid.CellsX; x++)
        {
          for (int y = 0; y < grid.CellsY; y++)
          {
            bits[x, y] = grid[x, y];
          }
        }

        object over = overwrite?.GetValue(tiles);

        replace.Invoke(tiles, new object[] { bits, over });
        reload.Invoke(tiles, null);
      }
      catch (Exception e)
      {
        Logger.Info("[Shift] repeinte impossible : " + (e.InnerException?.Message ?? e.Message));
      }
    }
  }
}
