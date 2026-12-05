namespace Minhaapi.models;

// Configurações do restaurante. A tabela tem uma linha só (Id = 1).
public class Configuracao
{
    public int Id { get; set; } = 1;

    // Se verdadeiro, todo atendimento precisa de uma ficha física
    public bool FichaObrigatoria { get; set; } = false;

    // Se falso (padrão), não deixa lançar bebida sem estoque
    public bool VenderSemEstoque { get; set; } = false;
}
