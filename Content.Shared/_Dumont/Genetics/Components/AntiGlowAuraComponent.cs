// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Shared.Genetics;

/// <summary>
///     Desenha uma aura escura suave ao redor do portador, simulando absorção de luz
///     sem usar luz de energia negativa (que recalcula a iluminação e pisca ao mover).
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class AntiGlowAuraComponent : Component
{
    /// <summary>
    ///     Raio da aura, em tiles.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Radius = 2f;

    /// <summary>
    ///     Opacidade máxima no centro da aura.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Strength = 0.65f;

    /// <summary>
    ///     Cor da aura; o alpha é multiplicado por <see cref="Strength"/>.
    /// </summary>
    [DataField, AutoNetworkedField]
    public Color Color = Color.FromHex("#04070D");
}
