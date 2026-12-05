namespace Minhaapi.models;

// Os dois perfis do sistema. Ficam em constantes para não espalhar texto solto
// pelo código: um erro de digitação em "Administrador" viraria uma falha de segurança silenciosa.
public static class Perfis
{
    public const string Administrador = "Administrador"; // configura, autoriza e acompanha
    public const string Caixa = "Caixa";                 // opera o atendimento
}
