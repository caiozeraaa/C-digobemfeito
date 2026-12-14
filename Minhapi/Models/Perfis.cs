namespace Minhaapi.models;

// os dois perfis do sistema. ficam em constantes para nao espalhar texto solto
// pelo codigo: um erro de digitacao em "administrador" viraria uma falha de seguranca silenciosa.
public static class Perfis
{
    public const string Administrador = "Administrador"; // configura, autoriza e acompanha
    public const string Caixa = "Caixa";                 // opera o atendimento
}
