using FortRise;
using Microsoft.Xna.Framework;
using TowerFall;

namespace TFModFortRiseShift
{
  /// <summary>
  /// SHIFT : le sol se souleve, le plafond descend, sans arret.
  ///
  /// **Il ne fournit aucun niveau, et c'est ce qui en fait sa valeur.** Le mode se joue
  /// sur les salles du jeu et sur celles des mods : chacune devient un autre mode, parce
  /// que les pans sortent de SON decor a elle. Livrer des arenes dediees aurait donne
  /// cinq terrains a apprendre ; ne rien livrer en donne autant qu'on en installe.
  ///
  /// **La condition de victoire ne change pas.** Le dernier debout gagne, les points se
  /// comptent comme d'habitude. Un mode qui change a la fois le terrain ET les regles
  /// demanderait de reapprendre deux choses a la fois, et l'on ne saurait plus laquelle
  /// des deux rend la partie interessante.
  /// </summary>
  public class Shift : IVersusGameMode, IRegisterable
  {
    private static ISubtextureEntry icon = null!;

    public static IVersusGameModeEntry Entry { get; private set; } = null!;

    public string Name => "Shift";
    public Color NameColor => Color.Plum;
    public ISubtextureEntry Icon => icon;
    public bool IsTeamMode => false;

    public static void Register(IModContent content, IModRegistry registry)
    {
      icon = registry.Subtextures.RegisterTexture(
          content.Root.GetRelativePath("Content/Atlas/gamemode.png"));

      Entry = registry.GameModes.RegisterVersusGameMode(new Shift());
    }

    public void OnStartGame(Session session)
    {
    }

    public RoundLogic OnCreateRoundLogic(Session session)
    {
      return new ShiftRoundLogic(session);
    }
  }
}
