# Projeto 

Conjunto de Apis para gerenciamento de gastos e renda individual

# Objetivo
    Facilitar o acompanhamento de gastos e renda individual através de apis que serão utilizadas futuramente em um front-end web e mobile.
    Eu gostaria de passar para um endpoint uma conjunto de estrutura que represente um gasto ou entrada financeira e que essa movimentação financeira seja salva em um banco de dados. Essas movimentações financeiras poderaão ser retornadas de forma agregada para que eu tenha o controle de quanto gastei e quanto ganhei em determinado período (mes, semana, ano, dia e etc).

# Requisitos funcionais

   * Cadastrar o valor, data de lançamento, descrição e tipo (exemplo de tipo: salário, dividendos e rendimentos) de entrada de valores monetários
   * Cadastrar o valor, data de lançamento, descrição e tipo de gasto (exemplo de tipo de gasto: conbustível, mercados e contas) da saída de valores monetários
   * Acompanhar o balanço entre entrada e saída de valores dentre de períodos configuraveis ( exemplo de períodos 1 mês, semanal e anual)
   * Cadastrar lançamentos de forma individual ou através de importação em massa por meio do preenchimento de planilha excel
   * Listar Valores lançados podendo filtrar por Data, valor, descrição ou tipo de lançamento

## Requisitos não funcionais

   * O código e valores de domínio deve ser escrito em Inglês. Comentários importantes devem ser adicionados em portugues
   * Ao escrever comentários, o comentário deve responder "O porquê, não o "O que faz" do código comentado.
   * A APi deve ser escrita em C# na ultima versão LTS
   * Banco de dados deve ser o postgres
   * A aplicação deve ser desenvolvida seguindo a arquitetura clean architecture com domain, infraestructure, aplication e presentation bem definidos
   * Crie testes automatizados para cada feature desenvolvida testando as principais funcionalidades e validações de entrada de dados.
   * As apis devem ser documentadas via swagger com o objetivo de faciliar o uso humano e de IA.