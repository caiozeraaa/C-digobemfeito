namespace Minhaapi.models;

// configuracoes do restaurante. a tabela tem uma linha so (id = 1).
public class Configuracao
{
    public int Id { get; set; } = 1;

    // se verdadeiro, todo atendimento precisa de uma ficha fisica
    public bool FichaObrigatoria { get; set; } = false;

    // se falso (padrao), nao deixa lancar bebida sem estoque
    public bool VenderSemEstoque { get; set; } = false;

    // soma de sangrias de um caixa que pode ser feita sem o administrador (regra 26)
    public decimal LimiteSangria { get; set; } = 200m;

    // se verdadeiro (padrao), todo suprimento exige e-mail e senha do administrador (regra 27)
    public bool SuprimentoExigeSenha { get; set; } = true;
}
