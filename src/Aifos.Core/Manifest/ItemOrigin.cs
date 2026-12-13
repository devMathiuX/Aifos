namespace Aifos.Core.Manifest;

/// <summary>De dónde viene un ítem. Cambia qué reglas de validación se aplican.</summary>
public enum ItemOrigin
{
    /// <summary>Del manifest remoto: tamaño y SHA-256 obligatorios.</summary>
    Manifest,

    /// <summary>Link agregado por el usuario: una sola parte, tamaño y SHA-256 opcionales.</summary>
    UserLink,
}
