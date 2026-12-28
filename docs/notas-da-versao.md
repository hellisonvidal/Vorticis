# Vorticis 1.4.8

## Novidades desta versão

### Fiscal: EFD-Reinf — Distribuição de lucros e dividendos (série R-4000)
- **Nova tela *Apuração › Obrigações › EFD-Reinf (Lucros R-4000)*:** controle completo das distribuições de lucros e dividendos aos sócios (natureza de rendimento **12001**), com lançamento individual ou **rateio automático proporcional ao % societário** cadastrado (ajustando eventuais centavos no sócio de maior participação).
- **Geração e exportação dos eventos XML (leiaute v2.1.2):** geração dos eventos `R-4010` (sócios pessoa física), `R-4020` (sócios pessoa jurídica) e `R-4099` (fechamento da série R-4000) por competência, com exportação em pacote `.zip` pronto para assinatura e transmissão.
- **Informe anual de lucros por sócio:** painel lateral consolidado por ano (quantidade de pagamentos e total anual por sócio), exportável em PDF, Excel e CSV.

Para atualizar, rode o instalador correspondente (**Setup-Vorticis-1.4.8.exe**, **Setup-Vorticis-Gerencial-1.4.8.exe** ou **Setup-Vorticis-Condominio-1.4.8.exe**) por cima da versão instalada: os dados são preservados e o banco é atualizado sozinho na primeira abertura.

---

# Vorticis 1.4.7

## Novidades desta versão

### Folha e eSocial
- **Pró-labore integrado ao eSocial:** sócios com pró-labore calculado agora geram automaticamente os eventos `S-1200` (categoria 722, `ideDmDev = PROLABORE`) e `S-1210`, e passam a contar como movimento no fechamento `S-1299` e na Etapa 7 do Assistente — fechando o ciclo do Simples Nacional Serviços (Fator R 28%) ponta a ponta.
- **Assistente eSocial mais seguro:** invalidação automática do cálculo de Fator R ao alterar faturamento, alíquotas ou opção de anexo; uso de INSS de outras fontes e dependentes cadastrados do sócio; confirmação obrigatória antes de transmitir em **Produção**; detecção correta de eventos rejeitados na Etapa 9 e respeito ao ambiente configurado na empresa ao gerar XMLs.

### Fiscal
- **Exportação JSON do MIT (DCTFWeb):** novo botão **Exportar JSON (MIT)** em *Obrigações › DCTFWeb (MIT)* para gerar o arquivo JSON com os débitos do mês.
- **Reforma Tributária / Simples 2027:** apuração de IBS/CBS marcada como informativa quando a empresa do Simples está na opção *Dentro do DAS* (evitando encerramento e guias duplicadas); compatibilidade da simulação do Simples com as chaves `CBS`/`IBS` das tabelas de 2027+; leitura correta de `data_inicio_ativ` (`DateOnly`) na opção IBS/CBS.

### Contábil, Escritório, ERP, Condomínio e Backup
- **Contábil:** correção na exportação `.xlsx` do modelo somente cabeçalho (agora preserva a linha de cabeçalho corretamente), validação de cabeçalhos duplicados e conflito de modo no layout customizado, e compatibilidade mantida com planilhas legadas (`CONTA`/`DC`).
- **Condomínio:** flags de marcação (`✓`), botões **Marcar abertas** / **Desmarcar** e **recebimento em lote** com cálculo automático de multa e juros legais por título, além de geração de cobranças e rateio em transação única.
- **Escritório e ERP:** renegociação de honorários, geração de cobranças/rateios e conclusão de pedidos agora executam dentro de transações atômicas com validação de concorrência.
- **Backup em nuvem:** seletor de pastas detectadas (OneDrive / Google Drive), botão **Espelhar último backup agora**, bloqueio de pasta nuvem igual à pasta local e reporte de falha no espelhamento do backup automático.
- **Estabilidade Desktop:** proteção contra exceções de I/O na leitura de certificados e handlers `async void` nas telas comuns.

Para atualizar, rode o instalador correspondente (**Setup-Vorticis-1.4.7.exe**, **Setup-Vorticis-Gerencial-1.4.7.exe** ou **Setup-Vorticis-Condominio-1.4.7.exe**) por cima da versão instalada: os dados são preservados e o banco é atualizado sozinho na primeira abertura.

---

# Vorticis 1.4.6

## Novidades desta versão

### Contábil: Importação de lançamentos contábeis com layout customizável
- **Layout personalizado com variáveis:** na tela *Integrações › Importar › Lançamentos contábeis*, o usuário pode abrir **Personalizar layout da planilha** para marcar ou desmarcar as variáveis desejadas (`Data`, `Conta débito`, `Conta crédito`, `Valor`, `Histórico`, `Centro de custo`, `Documento`, `Nº lançamento`, `Conta (partida)`, `D/C`, `Valor débito` e `Valor crédito`), renomear o cabeçalho de cada coluna e ajustar a ordem (**Subir coluna**, **Descer coluna** ou **Restaurar padrão**).
- **Planilha modelo somente com cabeçalho:** **Gerar planilha modelo (.xlsx)** passa a gerar o arquivo apenas com a linha de cabeçalho das variáveis escolhidas pelo usuário, sem linhas de exemplo, pronto para preenchimento direto.
- **Salvar lançamentos importados:** após conferir na pré-visualização, o botão **Salvar lançamentos importados** grava definitivamente os lançamentos validados no banco de dados.

Para atualizar, rode o instalador correspondente (**Setup-Vorticis-1.4.6.exe**, **Setup-Vorticis-Gerencial-1.4.6.exe** ou **Setup-Vorticis-Condominio-1.4.6.exe**) por cima da versão instalada: os dados são preservados e o banco é atualizado sozinho na primeira abertura.

---

# Vorticis 1.4.5

## Novidades desta versão

### Escritório: Renegociação de parcelas e marcação múltipla em Honorários
- **Flags de marcação em cada cobrança:** nova coluna com caixa de seleção (`✓`) na lista de *Financeiro › Honorários*, acompanhada dos botões **Marcar abertas** e **Desmarcar**, facilitando selecionar vários títulos de uma vez para **Baixar**, **Renegociar** ou **Excluir**.
- **Renegociação de parcelas em aberto:** novo botão **Renegociar** em *Financeiro › Honorários* que permite agrupar uma ou várias parcelas em aberto de um cliente, aplicar **juros**, **multa** e **desconto** opcionais, escolher a **quantidade de parcelas** (1 a 60), o **1º vencimento** e a **periodicidade** (mensal, quinzenal, semanal ou a cada 30 dias), cancelando automaticamente os títulos originais com registro do acordo e gerando as novas parcelas.

### Backup na nuvem (Google Drive / OneDrive)
- **Cópia automática para pasta sincronizada:** na tela *Configurações › Backup e restauração*, é possível ativar a cópia automática dos backups manuais e diários para uma pasta sincronizada do **Google Drive para Desktop** ou **OneDrive**, com detecção automática das pastas na máquina e controle de retenção.

### Folha: Assistente de geração e envio do eSocial e Fator R (Simples Nacional)
- **Envio direto pelo assistente:** novo botão **Gerar e enviar agora** no *Assistente de geração e envio do eSocial* para gerar, assinar e transmitir os eventos pendentes com o certificado padrão configurado.
- **Simples Nacional (Serviços) — Anexo III (28% Fator R) × Anexo V:** comparativo integrado no assistente que calcula o pró-labore necessário para atingir 28% sobre o faturamento (mensal ou RBT12 + 11 meses anteriores), compara o custo total entre Anexo III e Anexo V e permite aplicar o cálculo do pró-labore, gerar e enviar o eSocial automaticamente.

### Correções gerais
- **Contábil:** detecção de ciclos em `CodigoSuperior` na importação de ECD, persistência de quotas de depreciação "só fiscal" no Imobilizado e prevenção de agrupamento de documentos vazios na conciliação automática.
- **Folha:** cálculo de avos de 13º na rescisão com aviso prévio projetado na virada de ano, 13º líquido no Informe de Rendimentos, consistência do `S-1210` com a 1ª parcela do 13º, bloqueio de férias em competência contabilizada e acumulado de férias na rescisão.
- **Fiscal:** retenções de PIS/COFINS na importação de NFS-e ABRASF e vencimento da guia de CSRF (5952) ajustado para o dia 20 do mês seguinte (Lei 13.137/2015).
- **ERP, Condomínio e Desktop:** proteções adicionais de validação, descarte de recursos e tratamento de exceções nas telas.

Para atualizar, rode o instalador correspondente (**Setup-Vorticis-1.4.5.exe**, **Setup-Vorticis-Gerencial-1.4.5.exe** ou **Setup-Vorticis-Condominio-1.4.5.exe**) por cima da versão instalada: os dados são preservados e o banco é atualizado sozinho na primeira abertura.

---

# Vorticis 1.4.4

## Novidades desta versão

### Fiscal: IBS, CBS e Imposto Seletivo de ponta a ponta
- **Lançamentos de entrada e saída e Consulta de documentos:** novas colunas **IBS**, **CBS** e **IS** nas grades de documentos (e de itens na consulta), além da totalização automática no resumo da tela.
- **Livros fiscais e Resumo por CFOP:** `Livro de Entradas`, `Livro de Saídas` e `Resumo por CFOP` incluem automaticamente as colunas e totais de **IBS**, **CBS** e **IS** nos relatórios (PDF, Excel e CSV) sempre que houver tributos da Reforma Tributária nos documentos do período.
- **Apuração de IBS/CBS e geração automática de guias:** cartões executivos de KPI no topo da tela *Apuração › IBS e CBS* (IBS a recolher, CBS a recolher, IS a recolher e Total a recolher), barra responsiva e botão **Gerar guias** integrado à central de guias (gera automaticamente as guias de CBS, IBS e IS a partir das apurações encerradas, com vencimento no dia 20 do mês seguinte e sem duplicidade).

### Fiscal: Importação de NFS-e Padrão Nacional (ADN)
- **Leitura completa do XML da NFS-e Nacional:** suporte ao bloco `<IBSCBS>` (NT 004/2025 ADN em `<infNFSe>`/`<infDPS>` e `<gIBSCBS>`) e `<IS>`, preenchimento automático dos campos da Reforma Tributária por item e nos totais do documento, variantes de capitalização de PIS/COFINS e envelopes ADN.
- **Eventos de cancelamento do ADN:** reconhecimento automático de eventos `e101101` (cancelamento), `e101103` (cancelamento por substituição) e `e105102` (cancelamento de ofício) ao importar pastas/ZIPs de XML.

### Suite Empresarial
- **Ordem dos módulos:** **Escritório** passa a aparecer como primeiro módulo (à esquerda), seguido por **Contábil**, **Fiscal** e **Folha**, em todos os estilos de navegação.

Para atualizar, rode o instalador correspondente (**Setup-Vorticis-1.4.4.exe**, **Setup-Vorticis-Gerencial-1.4.4.exe** ou **Setup-Vorticis-Condominio-1.4.4.exe**) por cima da versão instalada: os dados são preservados e o banco é atualizado sozinho na primeira abertura.

---

# Vorticis 1.4.3

## Novidades desta versão

### Separação dos produtos e integração facilitada
- **Três produtos independentes com instalador e versão portátil próprios:**
  - **Vorticis Suite Empresarial** (`Setup-Vorticis-1.4.3.exe`): reúne os 4 módulos do escritório contábil (*Contábil*, *Escritório*, *Fiscal* e *Folha*).
  - **Vorticis Gerencial** (`Setup-Vorticis-Gerencial-1.4.3.exe`): instalação independente para o cliente empresarial, com PostgreSQL embutido ou conexão em rede.
  - **Vorticis Condomínio** (`Setup-Vorticis-Condominio-1.4.3.exe`): instalação independente para administração de condomínios, com PostgreSQL embutido ou conexão em rede.
- **Integração em 1 clique Gerencial ↔ Fiscal:** nova tela *Vorticis Gerencial › Integrações › Exportar para a contabilidade* (gera pacote `.zip` com participantes, produtos, notas fiscais, duplicatas/baixas e estoque) e *Vorticis Fiscal › Integrações › Importar do Vorticis Gerencial* (importação idempotente, sem duplicar registros, com prévia, validação de CNPJ e geração automática do inventário / bloco H).

### Melhorias em todos os módulos
- **Cartões executivos de KPI** nas principais telas operacionais de todos os módulos: *Honorários*, *Tarefas e prazos* (Escritório), *Cobranças e recebimentos* (Condomínio), *Painel do empresário* (Gerencial), *Duplicatas*, *Consulta de documentos fiscais* (Fiscal), *Folha mensal* (Folha) e *Bens do imobilizado* (Contábil).
- **Soma automática e cópia para Excel (`Ctrl+C`) em todas as listas:** ao marcar 2 ou mais linhas em listas com seleção múltipla, a barra mostra a quantidade marcada e a soma automática da coluna de valor; `Ctrl+C` (ou *Exportar › Copiar selecionadas*) copia o cabeçalho e as linhas visíveis prontas para colar no Excel/Calc.
- **Produtividade e segurança:** atalhos globais `Ctrl+N` (Incluir), `Ctrl+S` (Salvar) e `Esc` (Fechar ficha); barra de progresso discreta enquanto uma operação está em andamento; confirmações em todas as ações destrutivas (exclusões e cancelamentos); mensagens de validação fixas acima do rodapé em todas as fichas; botão **Abrir pasta** e espaço ocupado em *Backup e restauração*; exportação PDF/Excel/CSV na *Prestação de contas* do Condomínio.
- **Correções gerais e tema escuro:** preservação do flag `ModFrota` no cadastro de clientes, resets completos de formulários no Gerencial, Condomínio e Fiscal, barras responsivas (`WrapPanel`) para telas `1366×768` e substituição de cores fixas por recursos dinâmicos de tema.

Para atualizar, rode o instalador correspondente (**Setup-Vorticis-1.4.3.exe**, **Setup-Vorticis-Gerencial-1.4.3.exe** ou **Setup-Vorticis-Condominio-1.4.3.exe**) por cima da versão instalada: os dados são preservados e o banco é atualizado sozinho na primeira abertura.

---

# Vorticis 1.4.2

## Novidades desta versão

### Escritório
- **Lançamento de honorários:** corrigido o layout da janela *Novo honorário / Cobrança avulsa / Alterar cobrança* para manter os botões **Cancelar** e **Lançar/Gravar** sempre fixos no rodapé, sem sobreposição pela grade de prévia das parcelas.
- **Honorários do contrato:** as parcelas geradas pelos contratos passam a ser identificadas apenas como **Honorários**.
- **Baixa múltipla com juros e multa opcionais:** selecione dois ou mais títulos em aberto na lista de *Financeiro › Honorários* (`Ctrl` ou `Shift` + clique) e clique em **Baixar** para carregar todos os títulos selecionados de uma vez, com campos opcionais de **Juros** e **Multa** somados automaticamente ao valor recebido.
- **Novo layout dos relatórios do Escritório:** telas *Relatório de honorários*, *Produtividade da equipe*, *Certificados digitais a vencer* e *Carteira de clientes* aprimoradas com cartões de resumo no topo, filtros organizados, filtro por situação nos honorários, colunas fiéis a cada relatório, valores alinhados à direita e destaque visual em vencidos e totais.

Para atualizar, rode o **Setup-Vorticis-1.4.2.exe** por cima da versão instalada: os dados são preservados e o banco é atualizado sozinho na primeira abertura.

---

# Vorticis 1.4.1

## Novidades desta versão

### Fiscal: Simples Nacional a partir de 2027
- **Opção IBS/CBS do Simples:** registre, para cada semestre, se a empresa recolhe o IBS e a CBS dentro do DAS ou pelo regime regular (com vigência, data do pedido e protocolo). O programa avisa quando o pedido está fora da janela; os prazos de opção e cancelamento entram no calendário de obrigações.
- **DAS a partir de 01/2027:** a CBS ocupa o lugar do PIS e da COFINS e aparece o IBS na memória de cálculo. No regime regular, a parte do IBS e da CBS sai do DAS e vai para *Apuração › IBS e CBS*.
- **Limites:** sublimite de R$ 3,6 milhões também para o IBS, limite de exportação, excesso de até 20% e acima de 20%, e limite de início de atividade, com alertas na apuração.
- **Créditos de IBS/CBS das entradas** separados por fornecedores do Simples.
- **Conferência do PGDAS-D:** receitas da competência separadas e o IBS/CBS das notas, para comparar com o PGDAS-D pré-preenchido. A partir de 2027 a DEFIS passa a ser a informação anual dentro do PGDAS-D.
- **Atenção:** os percentuais da repartição de 2027 por anexo e faixa estão nos parâmetros legais (SIMPLES_NACIONAL, vigência 2027) como ponto de partida; confira com a Resolução CGSN 190/2026 e ajuste na tela de parâmetros legais.

### Em todos os módulos
- O seletor de empresas lista sempre em ordem crescente de código (0001, 0002...), como no Escritório.

### Contábil
- **Plano de contas em outra máscara:** os zeros à esquerda seguem sempre a largura de cada nível da máscara, sem mensagem de aviso.

Para atualizar, rode o **Setup-Vorticis-1.4.1.exe** por cima da versão instalada: os dados são preservados.

---

# Vorticis 1.4.0

## Novidades desta versão

### Folha
- **Vencimentos de contratos e férias** (*Relatórios*): contratos de experiência e a termo perto do fim (com o que fazer: prorrogar ou encerrar) e a data em que as férias precisam começar para não serem pagas em dobro.
- **Admitidos e desligados** (*Relatórios*): movimentação do período, com motivo, líquido da rescisão e a rotatividade.
- **Empréstimos consignados** (*Cálculos › Folha*): contratos dos funcionários, parcelas lançadas na folha da competência (rubrica 2013), quitação automática e margem consignável (35% da remuneração disponível).
- **Conferência do INSS (DCTFWeb)** (*Obrigações*): contribuições da competência (segurados, patronal, RAT, terceiros, salário-família) separando a folha do mês e o 13º, para conferir com a DCTFWeb antes do DARF.

### Fiscal
- **DIFAL (uso e consumo e ativo)** (*Apuração*): diferencial de alíquota das compras de outro estado, com base dupla ou única.
- **Conferência de tributação** (*Relatórios › Livros e apuração*): itens das notas com NCM, origem, CST, CFOP ou alíquota diferentes do cadastro do produto.

### Contábil
- **Lançamentos programados** (*Lançamentos › Contábeis*): aluguel, pró-labore, seguros e outros lançamentos mensais cadastrados uma vez e gerados a cada mês com um clique, sem duplicar.
- **Balancete consolidado** (*Relatórios › Contábeis*): soma de um grupo de empresas com o mesmo plano, com as contas a eliminar.

### Escritório
- **Gerar das obrigações** (*Tarefas e prazos*): cria as tarefas do mês do cliente a partir do calendário de obrigações da empresa dele.
- **Produtividade da equipe** e **Certificados digitais a vencer** (*Relatórios*).
- **Reajuste anual dos honorários** (*Financeiro › Honorários*): aplica o percentual do índice ao honorário, aos contratos e às cobranças em aberto do cliente.

### Gerencial
- **Orçamentos de venda**: o pedido pode ser gravado como orçamento, com validade, e virar pedido com **Aprovar orçamento**.
- **Vendedor e comissão** no pedido e o relatório **Comissões de vendedores**.

Para atualizar, use **Configurações › Atualizações do sistema** ou rode o **Setup-Vorticis-1.4.0.exe** por cima da versão instalada: os dados são preservados e o banco é atualizado sozinho na primeira abertura.

---

# Vorticis 1.3.0

## Novidades desta versão

### Folha: informe de rendimentos
- Nova tela **Relatórios › Informe de rendimentos**: o comprovante anual de rendimentos e de imposto retido de cada funcionário, no modelo da Receita Federal, para entregar até o último dia útil de fevereiro.
- Os valores vêm da folha, das férias, do 13º e das rescisões pagos no ano, conforme a incidência de imposto de renda de cada rubrica. A tela mostra os rendimentos tributáveis, o INSS, a pensão, o IRRF, as indenizações, os rendimentos isentos e o 13º salário com o seu imposto, com exportação para PDF, Excel e CSV.
- **Comprovantes (PDF)** gera o comprovante de todos os funcionários (um por página) ou de um só.
- Saiu do menu o item "RAIS e DIRF (em breve)": as duas declarações foram substituídas pelo eSocial e pela EFD-Reinf.

### Fiscal e Gerencial: curva ABC
- **Curva ABC de vendas** e **Curva ABC de compras** (no Fiscal em *Relatórios › Resumos*; no Gerencial em *Relatórios*): produtos, ou clientes e fornecedores, em ordem de valor, com a participação de cada um e a classe A, B ou C. A classe A reúne os poucos itens que fazem 80% do movimento.

Para atualizar, use **Configurações › Atualizações do sistema** ou rode o **Setup-Vorticis-1.3.0.exe** por cima da versão instalada: os dados são preservados.

---

# Vorticis 1.2.0

## Novidades desta versão

### Fiscal: opções nos campos de código
- Ao digitar uma nota manualmente, os campos de código têm a **lupa (ou F4)** com a lista de opções: **origem da mercadoria**, **CST do ICMS e CSOSN** (Simples Nacional), **CST do IPI**, **CST do PIS e da COFINS**, **unidade**, **CST do IBS/CBS e do Imposto Seletivo** e **classificação tributária**.
- As mesmas listas aparecem no cadastro de **Produtos** (unidade e CST de entrada e de saída) e nas **Regras fiscais**.

### Atualização por dentro do programa
- Nova tela **Configurações › Atualizações do sistema**: mostra a versão instalada e a mais nova, com as novidades, e o botão **Atualizar agora** baixa o instalador, fecha o programa e instala a nova versão sem perder os dados. Procura no site do Vorticis ou, se não houver, nas versões publicadas no GitHub.

Para atualizar, use **Configurações › Atualizações do sistema** ou rode o **Setup-Vorticis-1.2.0.exe** por cima da versão instalada: os dados são preservados.

---

# Vorticis 1.1.0

## Novidades desta versão

### Telas de lançamento
- **Contábil › Lançamentos:** botão **Copiar**, que abre um lançamento novo com as mesmas partidas do selecionado (contas, valores, histórico, documento, centro de custo e participante), para lançamentos que se repetem todo mês. O original não muda.
- **Fiscal › Notas de entrada e de saída:** botão **Copiar**, que abre uma nota nova com o cliente/fornecedor, os itens e os tributos (inclusive IBS, CBS e Imposto Seletivo) da selecionada, sem número, chave e parcelas.
- **Competências digitáveis:** os campos de mês/ano que não aceitavam digitação passaram a ser escolhidos por mês e ano (Fiscal: ajustes de ICMS, inventário e relação de ajustes; Folha: pró-labore; Condomínio: rateio, cobranças e prestação de contas).

### Revisão geral
- Compilação sem nenhum aviso e todos os testes automáticos (mais de 840) passando em todos os módulos, inclusive os testes do banco de dados.

Para atualizar, rode o **Setup-Vorticis-1.1.0.exe** por cima da versão instalada: os dados são preservados.

---

# Vorticis 1.0.9

## Novidades desta versão

### Fiscal: reforma tributária pronta para 2027
- **Alíquotas e regras de 2026 a 2033** nos parâmetros legais: em 2027, CBS de 11,2% (alíquota de referência de 11,3% calculada pelo TCU, menos 0,1 ponto; confira a resolução do Senado), IBS de 0,05% (UF) e 0,05% (município), fim do PIS e da COFINS, IPI zerado (salvo Zona Franca de Manaus) e início do Imposto Seletivo.
- **Lançamento de notas de entrada e saída:** cada item ganha o grupo **IBS, CBS e Imposto Seletivo** (CST, classificação tributária, redução, base, alíquotas e valores) e a caixa **Credita IBS/CBS**. O botão **Calcular IBS/CBS/IS** calcula pelas alíquotas do ano da nota e pela classificação (base sem ICMS, ISS, PIS e COFINS). A grade e os totais da nota mostram o IBS, a CBS e o IS, e o sistema avisa se a nota de 2027 em diante ainda tem PIS/COFINS ou IPI.
- **Cadastros › Classificação tributária (IBS/CBS):** os códigos cClassTrib que você usa, com o CST, a redução da alíquota e se a compra gera crédito.
- **Regras fiscais:** CST e classificação do IBS/CBS a sugerir nas saídas e o crédito de IBS/CBS nas entradas.
- **Importação de XML:** além do grupo IBS/CBS, lê a redução de alíquota e o Imposto Seletivo dos itens.
- **Apuração › IBS e CBS:** crédito só dos itens que creditam, saldo credor do mês anterior, Imposto Seletivo e, de 2027 em diante, **Encerrar** (o saldo credor passa para o mês seguinte) e **Reabrir**.

### Ligação com o Contábil
- De 2027 em diante, a contabilização das notas separa o IBS e a CBS: na venda, o cliente é debitado pelo valor mais o IBS/CBS e os tributos vão para as contas a recolher; na compra, o crédito vai para as contas a recuperar. O Imposto Seletivo da venda vai para a despesa e para a conta a recolher.
- O encerramento da apuração lança na contabilidade a compensação dos créditos com os débitos.
- As contas ficam em *Cadastros › Regras de contabilização*, aba **Provisões de impostos** (tributos IBS, CBS e IS).

Para atualizar, rode o **Setup-Vorticis-1.0.9.exe** por cima da versão instalada: os dados são preservados e o banco é atualizado sozinho na primeira abertura.

---

# Vorticis 1.0.8

## Novidades desta versão

### Escritório: um cliente de cada vez
- Saiu a opção **Todos os clientes** do topo: o Escritório trabalha sempre com o cliente escolhido em **Cliente:** (o escritório, 0001, vem escolhido). Tarefas, protocolos, contratos, honorários, o relatório de honorários e a carteira mostram só o que é dele.
- Nas janelas de inclusão (tarefa, protocolo, contrato, honorário e cobrança avulsa), o cliente é o do topo e não pode ser trocado: assim as informações de um cliente não se misturam com as de outro.

### Escritório › Gerador de contratos
- A ficha do contrato foi reorganizada em duas abas, **Condições** e **Texto do contrato**, sem textos sobrepostos.
- **Prazo** de 12 meses por padrão (de 1 a 120) e a caixa **Renovação automática**: quando vence a última parcela, o contrato lança sozinho as parcelas do prazo seguinte em *Financeiro › Honorários*. O texto do contrato inclui a cláusula de renovação.
- **Gerar parcelas do contrato** grava o contrato e lança as parcelas uma vez; **Estender parcelas** lança mais um prazo, a partir da competência seguinte à da última parcela, e estende a vigência. O quadro da ficha mostra quantas parcelas já foram lançadas e até quando.

### Escritório › Relatório de honorários
- O período é pelo **vencimento**, com datas (dia/mês/ano), e não mais pela competência.

Para atualizar, rode o **Setup-Vorticis-1.0.8.exe** por cima da versão instalada: os dados são preservados e o banco é atualizado sozinho na primeira abertura.

---

# Vorticis 1.0.7

## Novidades desta versão

### Escritório › Gerador de contratos
- O campo **Parte** passou a se chamar **Contratante** e já vem com o cliente escolhido no topo da tela, em **Cliente:**.
- **Prazo** do contrato em meses (12 de padrão): preenche o fim da vigência; 0 deixa o prazo indeterminado.
- **Gerar parcelas do contrato:** cria as parcelas do contrato (mensal, anual ou parcela única, durante o prazo, a partir do mês do início) e lança em *Financeiro › Honorários*, com o vencimento por **Competência (mês seguinte)** ou **Regime de caixa (mesmo mês)** e confirmação antes de lançar.

### Escritório › Financeiro › Honorários
- A pesquisa passa a ser pelo **vencimento** (datas de/até); a competência digitada fica só na inclusão de honorários e cobranças avulsas.
- Botão **Carregar**, que busca as cobranças lançadas, inclusive as parcelas geradas pelos contratos.
- Saiu o botão **Gerar do contrato**: as parcelas vêm do Gerador de contratos.

Para atualizar, rode o **Setup-Vorticis-1.0.7.exe** por cima da versão instalada: os dados são preservados.

---

# Vorticis 1.0.6

## Novidades desta versão

### Escritório › Financeiro › Honorários
- **Datas digitadas:** a competência é digitada como mês/ano (03/2027) e as datas como dia/mês/ano, na janela de lançamento e nos filtros *de* e *até*.
- **Vencimento por regime:** marque **Competência (mês seguinte)**, em que o honorário de 03/2027 vence em abril, ou **Regime de caixa (mesmo mês)**, em que vence em março. As caixas ficam no alto da tela e na janela de lançamento e valem também para **Gerar do contrato**.
- **Pagamento à vista:** marque **À vista, pago em** e digite a data: a cobrança entra já baixada, com o vencimento na data do pagamento.
- **Alterar:** corrige a competência, o vencimento, o valor e a descrição de uma cobrança em aberto.
- **Excluir várias de uma vez:** marque as cobranças com Ctrl ou Shift + clique e clique em **Excluir**; o sistema confirma a quantidade e o total. Depois de excluir, é possível lançar de novo as mesmas competências sem o aviso de honorário já lançado.
- A janela de **Cobrança avulsa** volta limpa a cada abertura, para lançar várias seguidas sem fechar a tela.

### Folha
- Correção na prévia da importação do eSocial: a lista de rubricas não fica mais vazia por um instante ao trocar a rubrica de destino.

Para atualizar, rode o **Setup-Vorticis-1.0.6.exe** por cima da versão instalada: os dados são preservados.

---

# Vorticis 1.0.5

## Novidades desta versão

### Escritório
- **Seletor de clientes no topo:** em **Cliente:** aparecem os clientes de *Cadastros › Clientes* (o escritório, 0001, é o primeiro), com **Todos os clientes** no alto. O cliente escolhido filtra as tarefas, os protocolos, os contratos, a carteira e os honorários.
- **Novo menu Financeiro › Honorários:** lance o honorário com competência, valor, dia do vencimento (ajustado nos meses mais curtos) e periodicidade, que cria as parcelas seguintes, com a prévia antes de lançar; **cobranças avulsas** para serviços extras; **Gerar do contrato**; **baixas** com data, valor e observação; estornar, cancelar e excluir; filtros por competência, situação e tipo.
- **Cadastro de clientes:** a aba *Módulos do contrato* passou a se chamar **Contrato** e tem o honorário do cliente (valor, vencimento e periodicidade **mensal**, **anual** ou **especial**) e os módulos contratados. As cobranças ficam só no Financeiro.

### Contábil
- **Comparar com anos anteriores:** em cada relatório (Balanço, Balancete, DRE, DFC, EBITDA, DMPL, DLPA, Razão e os gerenciais) a comparação agora é uma caixa só: marque **Comparar com anos anteriores** e escolha quantos anos (1 a 5). O relatório sai com o período escolhido e o mesmo período de cada ano anterior, com a variação em R$ e em %. A comparação entre outros períodos saiu.

Para atualizar, rode o **Setup-Vorticis-1.0.5.exe** por cima da versão instalada: os dados são preservados e o banco é atualizado sozinho na primeira abertura.

---

# Vorticis 1.0.4

## Novidades desta versão

### Contábil
- **Lançamento contábil mais simples:** o botão **+ Mais partidas** (abaixo da conta a crédito) acrescenta linhas de débito e crédito; o rodapé mostra só os totais de débitos, créditos e a diferença. Com mais de uma linha, tudo é gravado como um único lançamento, que precisa fechar. O centro de custo só aparece quando a empresa usa centros de custo, e as contas têm lupa (F4) no lugar do plano de contas ao lado.
- **Encerramento do exercício:** lupa nas contas de apuração, lucros e prejuízos.
- **Importar lançamentos** fica só em *Integrações*; a planilha modelo tem as colunas DEBITO e CREDITO separadas e aceita linhas só com débito ou só com crédito.
- **Importar SPED (ECD e ECF)** em *Integrações › Importar*: prévia, importação, relatório e Desfazer.
- **Plano de contas:** criar um novo plano com a máscara que você definir, usar um modelo em outra máscara e converter o plano da empresa para outra máscara (também ao alterar a máscara em *Empresas › Contabilidade*), com prévia antes de gravar.
- **Conta automática de clientes e fornecedores:** escolha as contas título em *Empresas › Contabilidade* e marque *Criar conta no plano de contas* na ficha (vale também no Fiscal).
- **BI › Evolução patrimonial:** ativo, passivo, patrimônio líquido e resultado mês a mês ou por ano, com gráfico e variação.

### Fiscal
- **Importar SPED (EFD ICMS/IPI e EFD-Contribuições)** em *Integrações*.
- **Simples Nacional × IBS/CBS:** compara o imposto de hoje com o de 2026 a 2033, com IBS/CBS dentro ou fora do DAS. Os percentuais da transição estão nos parâmetros legais e devem ser conferidos com a legislação.
- Lupa (F4) nos campos de CFOP, NCM, código de ajuste e participante.

### Folha
- **Importar eSocial** em *Integrações › Importar*: eventos do portal (XML ou ZIP) ou baixados com o certificado; cadastra empregador, rubricas, funcionários, afastamentos e o histórico de remunerações para continuar a folha (médias de férias e 13º, saldos de férias).

### Em todos os módulos
- **Inclusão em janela:** as telas de cadastro mostram a lista e a ficha abre numa janela por cima (Incluir, Alterar, duplo clique ou Enter). Inclui as regras de depreciação.
- **Contadores:** a janela de inclusão foi reorganizada (um tipo por vez, campos alinhados).

Para atualizar, rode o **Setup-Vorticis-1.0.4.exe** por cima da versão instalada: os dados são preservados.

---

# Vorticis 1.0.3

## Novidades desta versão

### Suite
- **A Vorticis Suite Empresarial ganhou a aparência nova dos módulos:** barra de menus clara com a faixa na cor do módulo à frente, a empresa num seletor arredondado e o seu usuário com as iniciais num círculo, as mesmas etiquetas arredondadas das funções abertas e os mesmos botões, campos e listas, nos cinco visuais e nos temas claro e escuro.

Para atualizar, rode o **Setup-Vorticis-1.0.3.exe** por cima da versão instalada: os dados são preservados.

---

# Vorticis 1.0.2

## Novidades desta versão

### Escritório
- **O escritório é a empresa 0001 e já entra como o cliente 0001.** Em *Cadastros › Dados do escritório* (que não é mais o cadastro geral de empresas) o escritório recebe o código 0001 e é incluído sozinho no cadastro de clientes, em primeiro na lista; os clientes seguintes ficam com 0002, 0003... É do cadastro de clientes que o sistema todo é alimentado: os módulos marcados no cliente 0001 valem para a própria empresa do escritório.
- **Clientes, Tarefas e prazos e Protocolos** mostram a lista na tela e a ficha abre numa janela por cima (Incluir, Alterar, duplo clique ou Enter).
- Os parâmetros do Escritório ficam só em *Cadastros › Parâmetros*.

### Contábil
- **Plano de contas:** a tela mostra todas as contas e a ficha da conta abre em janela. **Importar contas do Excel** acrescenta ao plano só as contas que você marcar na planilha, sem trocar o plano.

### Usuários
- Dados pessoais e de contato do usuário: CPF, e-mail, telefone, celular, admissão, cargo e departamento.
- **Módulos que o usuário pode acessar:** desmarcado, o módulo fica bloqueado para ele.

### Em todos os módulos
- **Exportar a lista:** toda lista ganha o botão Exportar (Excel, CSV ou PDF) com o que está na tela.
- **Histórico de alterações** (*Configurações*, administrador): quem incluiu, alterou ou excluiu cada cadastro, quando e o que mudou.
- **Backup automático diário**, guardando os 7 últimos (*Configurações › Backup e restauração*).
- **Bloqueio por inatividade:** depois de 15 minutos sem uso a tela pede a senha (ajuste em *Preferências*; 0 desliga).
- **Ajuda › Verificar atualizações.**
- Aparência mais moderna nos módulos abertos sozinhos: cabeçalho com o selo do módulo, a empresa e o usuário.

### Suite
- **Cinco visuais:** Clássico renovado, Barra lateral, Faixa de opções, Início em mosaico e Busca primeiro. Quem usava um dos visuais retirados passa para o mais parecido.

Para atualizar, rode o **Setup-Vorticis-1.0.2.exe** por cima da versão instalada: os dados são preservados e o banco é atualizado sozinho na primeira abertura.

---

# Vorticis 1.0.1

## Novidades desta versão

- **Dez visuais para a Vorticis Suite Empresarial.** No botão **Visual** (ou em *Exibir › Visual da Suite*) cada pessoa escolhe, pela imagem, o visual que mais lhe agrada; a troca é imediata e fica gravada para o usuário:
  1. Clássico renovado (padrão, igual aos módulos separados);
  2. Barra lateral;
  3. Barra de comandos, com as funções mais usadas e o caminho da tela;
  4. Lista e ficha: nos cadastros, a lista à esquerda e a ficha à direita;
  5. Faixa de opções;
  6. Início em mosaico;
  7. Trilho compacto;
  8. Área em painéis, com as funções abertas, favoritos, recentes e a árvore;
  9. Busca primeiro: "O que você quer fazer?" no centro da tela;
  10. Alta densidade: tema escuro, mais linhas por tela e as teclas de atalho no rodapé.
- **Ctrl+K (Ir para…)** em todos os visuais.
- Quem já usava a Suite continua no visual equivalente ao layout escolhido antes.

Para atualizar, rode o **Setup-Vorticis-1.0.1.exe** por cima da versão instalada: os dados são preservados.

---

# Vorticis 1.0.0

Primeira versão para uso no dia a dia. A partir dela, cada atualização ganha um número novo (1.0.1 para correções, 1.1.0 para funções novas) e estas notas contam o que mudou.

## Como instalar ou atualizar

1. Baixe o **Setup-Vorticis-1.1.0.exe** desta página e execute. Não precisa de senha de administrador do Windows.
2. Escolha os módulos. O instalador prepara o banco de dados sozinho.
3. Na primeira vez, entre com **vorticis / vorticis** e cadastre o administrador do escritório: a partir daí esse acesso deixa de valer.
4. Para atualizar no futuro, rode o instalador da versão nova por cima: **os dados são preservados** e o banco é atualizado sozinho na primeira abertura.

Quem prefere não instalar pode usar o **VorticisSuiteEmpresarial-portatil-1.1.0.zip**: descompacte numa pasta e abra o `VorticisSuite.exe`.

**Antes de começar:** em *Configurações › Backup*, escolha a pasta das cópias de segurança (de preferência num disco externo ou numa pasta sincronizada com a nuvem) e faça uma cópia ao fim de cada dia de trabalho.

## O que vem nesta versão

- **Escritório**: clientes, contratos, honorários e cobranças, usuários e acessos centralizados. É o único lugar onde se escolhe em quais módulos cada empresa é usada.
- **Contábil**: plano de contas (com importação), lançamentos, conciliações, imobilizado e depreciação, balancete, razão, diário, DRE, balanço, DMPL, DLPA, fluxo de caixa, livros em PDF, ECD e ECF.
- **Fiscal**: notas de entrada e saída (digitação e importação de XML de NF-e, NFC-e, NFS-e e CT-e), regras fiscais e de contabilização, livros, apuração de ICMS, IPI, PIS/COFINS, Simples Nacional, Lucro Presumido e Real, DCTFWeb, planejamento tributário, EFD ICMS/IPI e a preparação para o IBS e a CBS.
- **Folha**: funcionários, sócios e pró-labore, folha mensal, férias, 13º, rescisões, contabilização, eSocial e FGTS Digital.
- **Gerencial** e **Condomínio**.
- **Vorticis Suite Empresarial**: todos os módulos numa só janela, com cinco layouts e tema claro ou escuro.

### Novidades desde a versão anterior (0.4.0)

- Os campos de valor mostram o número com ponto de milhar e duas casas (1.234,56) ao sair do campo.
- Lupa (ou F4) nos campos de conta, histórico, participante, centro de custo e produto para pesquisar o que informar; as listas de escolha longas ganham a caixa **Pesquisar na lista**.
- Fiscal: na janela da nota, os itens ficam na própria aba **Nota**; *Contabilizar notas fiscais*, *Importar NFS-e* e *Importar CT-e* passam para o menu **Integrações**.
- A escolha dos módulos de cada empresa fica só no Escritório.

O manual completo está em *Ajuda › Manual* (tecla **F1** abre o tópico da tela em uso).
