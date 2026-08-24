using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Monocle;
using TowerFall;

namespace TFModFortRiseShift
{
  /// <summary>
  /// La manche : le terrain ne tient pas en place.
  ///
  /// **Elle descend de la logique du dernier survivant, telle quelle.** Le mode ne change
  /// ni la condition de victoire, ni les reapparitions, ni le decompte : il change le
  /// SOL. Tout ce qu'on ajoute est un rythme - de temps en temps, un pan sort quelque
  /// part - et rien de ce que le jeu sait deja faire n'avait besoin d'etre reecrit.
  ///
  /// **Les pans sortent du DECOR EXISTANT, pas du vide.** On cherche une surface ou l'on
  /// marche - de la pierre, du vide juste au-dessus - et le pan monte de la. C'est ce
  /// qui fait qu'il a l'air de faire partie du niveau au lieu d'y avoir ete pose : le
  /// sol se souleve, il n'apparait pas.
  ///
  /// **Le plafond, lui, tombe d'en haut**, sur toute une bande. Les deux gestes ne se
  /// jouent pas pareil - l'un coupe un passage, l'autre ecrase une zone - et c'est
  /// l'alternance qui empeche le mode de devenir une habitude.
  /// </summary>
  public class ShiftRoundLogic : LastManStandingRoundLogic
  {
    /// <summary>Images avant le premier mouvement : le temps de se placer.</summary>
    private const float OPENING = 150f;

    /// <summary>Images entre deux mouvements.</summary>
    private const float SPACING = 150f;

    /// <summary>Pans simultanes, au plus. Au-dela le terrain n'est plus lisible.</summary>
    private const int MOST = 4;

    /// <summary>Un mouvement sur combien est un plafond qui descend.</summary>
    private const int CEILING_IN = 3;

    /// <summary>Essais de recherche d'une surface avant d'abandonner un tour.</summary>
    private const int TRIES = 40;

    private readonly List<Slab> slabs = new List<Slab>();

    private float next = OPENING;
    private int turn;

    public ShiftRoundLogic(Session session) : base(session)
    {
    }

    public override void OnLevelLoadFinish()
    {
      base.OnLevelLoadFinish();

      slabs.Clear();
      next = OPENING;
      turn = 0;
    }

    public override void OnUpdate()
    {
      base.OnUpdate();

      try
      {
        Advance();
      }
      catch (Exception e)
      {
        Logger.Error("ShiftRoundLogic.OnUpdate: " + e);
      }
    }

    private void Advance()
    {
      Level level = Session?.CurrentLevel;

      if (level == null || !RoundStarted)
      {
        return;
      }

      for (int i = slabs.Count - 1; i >= 0; i--)
      {
        if (slabs[i] == null || slabs[i].Scene == null)
        {
          slabs.RemoveAt(i);
        }
      }

      next -= Engine.TimeMult;

      if (next > 0f || slabs.Count >= MOST)
      {
        return;
      }

      next = SPACING;
      turn++;

      Slab slab = turn % CEILING_IN == 0 ? Ceiling(level) : Floor(level);

      if (slab == null)
      {
        return;
      }

      level.Add(slab);
      slabs.Add(slab);
    }

    /// <summary>
    /// Un pan qui sort du sol.
    ///
    /// La surface est cherchee et non devinee : on tire une colonne au hasard et l'on
    /// descend jusqu'a trouver de la pierre surmontee de vide. Un niveau est fait de
    /// dizaines de formes differentes, et il n'y a aucune hauteur de sol commune a
    /// toutes.
    /// </summary>
    private static Slab Floor(Level level)
    {
      Grid grid = level?.Tiles?.Grid;

      if (grid == null)
      {
        return null;
      }

      for (int i = 0; i < TRIES; i++)
      {
        int x = Calc.Random.Range(1, grid.CellsX - 4);

        for (int y = 2; y < grid.CellsY - 1; y++)
        {
          if (!grid[x, y] || grid[x, y - 1])
          {
            continue;
          }

          int width = Calc.Random.Range(2, 5);
          int travel = -Calc.Random.Range(2, 5);

          // Le pan part DE la surface : sa premiere rangee est celle du vide juste
          // au-dessus de la pierre, donc il pousse ce qui s'y trouve.
          return new Slab(x, y - 1, Math.Min(width, grid.CellsX - x - 1), 2, travel,
              Calc.Random.Range(90f, 180f));
        }
      }

      return null;
    }

    /// <summary>
    /// Une bande de plafond qui descend.
    ///
    /// Elle part de la deuxieme rangee et non de la premiere : la rangee du haut est le
    /// plafond du niveau, et poser un pan dedans ne se verrait pas bouger.
    /// </summary>
    private static Slab Ceiling(Level level)
    {
      Grid grid = level?.Tiles?.Grid;

      if (grid == null)
      {
        return null;
      }

      int width = Calc.Random.Range(6, 12);
      int x = Calc.Random.Range(1, Math.Max(2, grid.CellsX - width - 1));
      int travel = Calc.Random.Range(4, 8);

      return new Slab(x, 1, width, 2, travel, Calc.Random.Range(60f, 120f));
    }
  }
}
