using System;
using FortRise;
using Microsoft.Extensions.Logging;

namespace TFModFortRiseShift
{
  /// <summary>
  /// Terrain mouvant : des pans de pierre sortent du sol et le plafond descend, sur
  /// n'importe quelle salle de versus.
  /// </summary>
  public class TFModFortRiseShiftModule : Mod
  {
    public static TFModFortRiseShiftModule Instance;

    private static Type[] Registerables = [
        typeof(Shift),
    ];

    public TFModFortRiseShiftModule(IModContent content, IModuleContext context, ILogger logger)
        : base(content, context, logger)
    {
      Instance = this;
      TFModFortRiseShift.Logger.Init(logger);

      foreach (var registerable in Registerables)
      {
        // Une inscription qui echoue - une image manquante, par exemple - ne doit pas
        // empecher le JEU de demarrer. Le prix d'un mode absent est une ligne de
        // journal ; celui d'un jeu qui ne se lance plus est la soiree.
        try
        {
          registerable.GetMethod(nameof(IRegisterable.Register))!
              .Invoke(null, [content, context.Registry]);
        }
        catch (Exception e)
        {
          TFModFortRiseShift.Logger.Error(
              $"{registerable.Name} non inscrit : {e.InnerException?.Message ?? e.Message}");
        }
      }
    }
  }
}
