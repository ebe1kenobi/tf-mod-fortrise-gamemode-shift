using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Monocle;
using TowerFall;

namespace TFModFortRiseShift
{
  /// <summary>
  /// Un pan de pierre qui sort du decor, tient un moment, puis rentre.
  ///
  /// **Il ecrit dans la GRILLE du niveau, celle des tuiles.** C'est ce qui garantit
  /// qu'un pan arrete les fleches, porte les archers et se traverse comme le reste,
  /// sans avoir a l'apprendre a chacun : pour le jeu, c'est du decor. Poser une entite
  /// solide a la place aurait demande de convaincre tout le reste du jeu qu'elle en est
  /// une.
  ///
  /// **Il se DESSINE lui-meme, et c'est obligatoire.** La grille de collision et la
  /// planche de tuiles sont deux choses separees : la seconde est peinte une fois au
  /// chargement, et rien ne la rafraichit. Sans ce dessin on marcherait sur du vide et
  /// l'on se cognerait a de l'air - le pire defaut possible pour un mode dont le sujet
  /// est justement le terrain.
  ///
  /// **Il PORTE ce qui se tient dessus.** Un pan qui monte a travers un archer le
  /// laisserait enferme dans la pierre ; on le pousse donc devant soi, et s'il n'y a
  /// plus de place, il est ecrase. C'est la seule mort que ce mode ajoute, et elle est
  /// annoncee : le pan clignote avant de partir.
  /// </summary>
  public class Slab : Entity
  {
    /// <summary>Cote d'une case, en pixels. C'est la grille du jeu.</summary>
    public const int CELL = 10;

    /// <summary>Derriere les archers, devant le fond.</summary>
    private const int LAYER_DEPTH = -60;

    /// <summary>Images d'annonce avant le depart.</summary>
    private const float WARN = 50f;

    /// <summary>Images par case parcourue. Bas = rapide.</summary>
    private const float PACE = 9f;

    private static readonly Color Dark = Calc.HexToColor("3C3749");
    private static readonly Color Body = Calc.HexToColor("827AA0");
    private static readonly Color Light = Calc.HexToColor("D7D2EB");

    private readonly int left;
    private readonly int width;
    private readonly int height;

    /// <summary>Rangee de depart du HAUT du pan, en cases.</summary>
    private readonly int home;

    /// <summary>Cases parcourues au total. Negatif pour monter.</summary>
    private readonly int travel;

    private readonly float hold;

    /// <summary>Rangee courante du haut du pan.</summary>
    private int top;

    private float warn = WARN;
    private float step;
    private float rest;
    private bool back;

    /// <summary>Les cases que CE pan a posees, pour ne retirer que les siennes.</summary>
    private readonly List<Point> owned = new List<Point>();

    public Slab(int left, int top, int width, int height, int travel, float hold)
    {
      this.left = left;
      this.width = width;
      this.height = height;
      this.travel = travel;
      this.hold = hold;

      home = top;
      this.top = top;

      Depth = LAYER_DEPTH;
    }

    public override void Update()
    {
      base.Update();

      var level = Scene as Level;

      if (level == null)
      {
        RemoveSelf();
        return;
      }

      if (warn > 0f)
      {
        warn -= Engine.TimeMult;
        return;
      }

      // Le premier pas pose la pierre : avant cela le pan n'existe que comme
      // avertissement, et l'on peut encore s'ecarter.
      if (owned.Count == 0)
      {
        Occupy(level);
        // Les sons du jeu pour ses propres blocs mobiles : ils existent, ils sont
        // reconnaissables, et les reutiliser rattache le pan au vocabulaire du jeu.
        Sounds.env_movingBlockStart.Play(Middle, 0.7f);
      }

      if (rest > 0f)
      {
        rest -= Engine.TimeMult;
        return;
      }

      step -= Engine.TimeMult;

      if (step > 0f)
      {
        return;
      }

      step = PACE;
      Advance(level);
    }

    private float Middle => (left + width / 2f) * CELL;

    /// <summary>Rangee visee a ce moment du cycle.</summary>
    private int Goal => back ? home : home + travel;

    private void Advance(Level level)
    {
      if (top == Goal)
      {
        if (back)
        {
          // Rentre et fini : on rend les cases au niveau et l'on s'efface.
          Release(level);
          RemoveSelf();
          return;
        }

        back = true;
        rest = hold;
        Sounds.env_movingBlockEnd.Play(Middle, 0.6f);
        return;
      }

      int direction = Math.Sign(Goal - top);

      Release(level);
      top += direction;
      Carry(level, direction);
      Occupy(level);
    }

    /// <summary>Ecrit les cases du pan dans la grille.</summary>
    private void Occupy(Level level)
    {
      Grid grid = level?.Tiles?.Grid;

      if (grid == null)
      {
        return;
      }

      owned.Clear();

      for (int y = top; y < top + height; y++)
      {
        for (int x = left; x < left + width; x++)
        {
          if (x < 0 || y < 0 || x >= grid.CellsX || y >= grid.CellsY)
          {
            continue;
          }

          // On ne note QUE les cases qu'on a rendues solides. Reprendre une case qui
          // l'etait deja - le vrai decor - et la rendre ensuite creuserait un trou
          // permanent dans le niveau.
          if (grid[x, y])
          {
            continue;
          }

          grid[x, y] = true;
          owned.Add(new Point(x, y));
        }
      }

      // Le decor suit la grille : c'est le JEU qui repeint, avec ses propres tuiles et
      // son propre choix de bords selon les voisines.
      RealTiles.Repaint(level);
    }

    /// <summary>Rend au niveau les cases que ce pan avait posees.</summary>
    private void Release(Level level)
    {
      Grid grid = level?.Tiles?.Grid;

      if (grid == null)
      {
        owned.Clear();
        return;
      }

      foreach (Point cell in owned)
      {
        if (cell.X >= 0 && cell.Y >= 0 && cell.X < grid.CellsX && cell.Y < grid.CellsY)
        {
          grid[cell.X, cell.Y] = false;
        }
      }

      owned.Clear();

      RealTiles.Repaint(level);
    }

    /// <summary>
    /// Emmene ce qui se trouve sur le chemin du pan.
    ///
    /// Vers le HAUT on pousse ce qui est pose dessus, vers le bas ce qui est dessous.
    /// Dans les deux cas, un archer qui se retrouve dans la pierre apres avoir ete
    /// pousse est ecrase : il n'y avait pas de place, et le laisser dedans serait pire -
    /// on ne peut pas sortir d'un solide, ni meme mourir dedans.
    /// </summary>
    private void Carry(Level level, int direction)
    {
      float faceBefore = (top - direction) * CELL;
      float faceAfter = top * CELL;
      float bottomBefore = faceBefore + height * CELL;
      float bottomAfter = faceAfter + height * CELL;

      foreach (Entity entity in level[GameTags.Player])
      {
        var player = entity as Player;

        if (player == null || player.Dead)
        {
          continue;
        }

        if (player.X < left * CELL || player.X > (left + width) * CELL)
        {
          continue;
        }

        if (direction < 0)
        {
          // Le pan monte : on emmene qui se tenait sur sa face superieure.
          if (player.Y < faceBefore - CELL || player.Y > bottomBefore)
          {
            continue;
          }

          player.Y = faceAfter;
        }
        else
        {
          // Le pan descend : on pousse qui se trouve sous sa face inferieure.
          if (player.Y < faceBefore || player.Y > bottomBefore + CELL)
          {
            continue;
          }

          player.Y = bottomAfter + CELL;
        }

        player.Speed.Y = 0f;

        if (player.CollideCheck(GameTags.Solid))
        {
          player.Hurt(DeathCause.Shock, player.Position, -1, null);
        }
      }
    }

    public override void Removed()
    {
      base.Removed();

      // TOUJOURS rendre les cases, meme si l'on est retire autrement que par la fin du
      // cycle - fin de manche, niveau change. Les laisser solides ferait un mur
      // invisible dans le niveau suivant.
      Release(Scene as Level);
    }

    public override void Render()
    {
      base.Render();

      float x = left * CELL;
      float y = top * CELL;
      float w = width * CELL;
      float h = height * CELL;

      if (warn > 0f)
      {
        // L'annonce : un contour qui clignote la ou la pierre va sortir. Sans elle, le
        // mode serait une suite de morts qu'on ne peut pas anticiper.
        float blink = 0.25f + 0.45f * Math.Abs((float)Math.Sin(warn * 0.25f));

        Draw.Rect(x, y, w, 2f, Light * blink);
        Draw.Rect(x, y + h - 2f, w, 2f, Light * blink);
        Draw.Rect(x, y, 2f, h, Light * blink);
        Draw.Rect(x + w - 2f, y, 2f, h, Light * blink);
        return;
      }

      // **Le pan ne se dessine plus lui-meme : ce sont les VRAIES tuiles qui bougent.**
      //
      // Il se peignait en rectangles - un corps, un liseré, des joints - et cela se
      // voyait : un aplat n'a ni l'usure, ni les bords, ni les jointures des tuiles d'a
      // cote, et l'on lisait tout de suite un graphisme rapporte plutot qu'un morceau
      // du niveau. Le jeu repeint desormais son decor a partir de la grille (voir
      // RealTiles), avec son propre choix de tuile selon les voisines.
      //
      // Le repli garde l'ancien dessin : sans lui, une version du jeu qui refuserait la
      // repeinte donnerait des pans totalement invisibles - on marcherait sur du vide et
      // l'on se cognerait a de l'air, le pire defaut possible pour ce mode.
      if (RealTiles.Works)
      {
        return;
      }

      Draw.Rect(x, y, w, h, Body);
      Draw.Rect(x, y, w, 2f, Light);
      Draw.Rect(x, y + h - 3f, w, 3f, Dark);

      for (int i = 1; i < width; i++)
      {
        Draw.Rect(x + i * CELL, y + 2f, 1f, h - 5f, Dark * 0.5f);
      }
    }
  }
}
