# Escritório

Módulo **Vorticis Escritório** (ícone azul): o gerenciador **do próprio escritório contábil**. O Escritório **não é o cadastro geral de empresas**: o cadastro de **clientes** serve para acompanhar as empresas contratadas, e é a partir dele que o trabalho nas empresas começa. As empresas usadas nos demais módulos são os **clientes** cadastrados aqui: o cliente é levado, já com os dados da Receita, para os módulos que ele contratou (Contabilidade, Fiscal, Folha, Condomínio, Gerencial). O Escritório não tem cadastro de fornecedores. O dono das tarefas, protocolos, honorários e contratos é sempre o **próprio escritório**.

### Escolher o cliente no topo da tela

No topo da tela, em **Cliente:**, ficam os clientes de *Cadastros › Clientes* (o escritório, 0001, é o primeiro e já vem escolhido). O Escritório trabalha **sempre com um cliente de cada vez**, para não misturar as informações:
- As telas mostram **só o que é do cliente escolhido**: as tarefas (*Tarefas e prazos*), os protocolos, os contratos, os honorários, o relatório de honorários e a carteira. Em *Cadastros › Clientes*, a ficha dele já vem selecionada.
- O que você inclui (tarefa, protocolo, contrato, honorário ou cobrança avulsa) fica sempre para o cliente do topo: nas janelas, o cliente aparece preenchido e não pode ser trocado. Para trabalhar com outro cliente, troque no topo.
- Cliente incluído, alterado ou excluído em *Cadastros › Clientes* já aparece (ou sai) da lista na hora.

Veja também [Filtros nas listas](01-primeiros-passos.md#filtros-nas-listas): toda lista deste módulo tem busca rápida e filtros por coluna.

## Primeiro uso

Na instalação, o Escritório é o módulo aberto ao final. Depois de entrar com o administrador, se ainda não houver escritório cadastrado, a tela *Cadastros › Dados do escritório* abre sozinha: cadastre o seu escritório contábil e, em seguida, as empresas atendidas em *Cadastros › Clientes*, marcando os módulos de cada uma. O próprio escritório já entra como o **cliente 0001**, o primeiro da lista; os clientes seguintes ficam com 0002, 0003...

O Escritório também administra a suíte: **usuários e controle de acesso** (*Configurações › Usuários e controle de acesso*) e o **banco de dados** (*Configurações › Banco de dados*: conexão, backup e restauração, senha do administrador e limpeza). Com o Escritório instalado, essas funções saem dos outros módulos.

## Dados do escritório

**Para que serve:** cadastrar o próprio escritório contábil (o contador), que é o escolhido no topo da tela e o dono das tarefas, protocolos, honorários e contratos.
**Onde fica:** *Cadastros › Dados do escritório* (primeiro item do menu).

Esta tela **não é o cadastro geral de empresas**: mostra só o escritório, sem plano de contas, sócios, contadores, módulos ou primeiro exercício. Digite o **CNPJ**, clique em **Buscar dados na Receita**, confira os dados e clique em **Salvar**.

- O escritório recebe o **código 0001** (o primeiro da numeração das empresas) e entra **sozinho no cadastro de clientes como o cliente 0001**, o primeiro da lista, com os mesmos dados.
- É do **cadastro de clientes** que o sistema todo é alimentado: os próximos clientes ficam com **0002**, **0003** e assim por diante, e cada um vai para os módulos que contratou.
- Para fazer nos módulos a contabilidade, a folha ou o fiscal do próprio escritório, abra o cliente **0001** e marque os módulos na aba **Contrato**: vale para a própria empresa do escritório, sem criar outra.
- O cliente 0001 não pode ser excluído (para não usá-lo, desmarque **Ativo**).

### Empresas cadastradas direto nos módulos
Uma empresa incluída no cadastro de empresas do Contábil, do Fiscal ou da Folha fica ativa só naquele módulo. Para acompanhá-la no Escritório (tarefas, honorários) e escolher os outros módulos, cadastre-a como cliente com o **mesmo CNPJ**: o cliente fica ligado à empresa que já existe (nada é duplicado) e os módulos marcados no contrato passam a valer para ela.

## Clientes

**Para que serve:** cadastrar quem o escritório atende, levar o cliente para os módulos do contrato e controlar os honorários dele.
**Onde fica:** *Cadastros › Clientes*.

A tela mostra **todos os clientes cadastrados**, em ordem de código — o primeiro é o próprio escritório, **0001** — numa lista (código, razão social, nome fantasia, CNPJ/CPF, regime, município, contato, módulos contratados e situação), com o filtro por código, nome ou documento. A **ficha do cliente** abre numa janela por cima da lista:
- **Incluir** abre a ficha em branco; **Alterar** abre a do cliente selecionado já liberada para edição;
- **duplo clique** (ou **Enter**) num cliente, ou o botão **Abrir ficha**, mostra a ficha só para consulta — nela, **Alterar** libera a edição e **Fechar** volta à lista;
- na edição, **Salvar** grava e fecha a ficha; **Cancelar** (ou fechar a janela, ou **Esc**) desiste do que foi digitado.

### Dados cadastrais
1. Clique em **Incluir**; o código é sugerido.
2. Digite o **CNPJ/CPF** e clique em **Buscar na Receita**: razão social, nome fantasia, natureza jurídica, CNAE, início das atividades, endereço, município (com o código IBGE), e-mail e telefone são preenchidos, como no cadastro de empresas. O regime vem sugerido quando o cliente é do Simples ou MEI; nos demais, escolha **Regime tributário**.
3. Complete o que faltar (contato, inscrição estadual, observação).
4. **Salvar**. Cliente com tarefas, honorários, protocolos ou contratos não pode ser excluído: desmarque **Ativo**.

### Contrato

A aba **Contrato** tem o honorário do cliente e os módulos contratados.

**Honorário:**
1. Informe o **Valor do honorário** (em reais, com os centavos), o **Dia do vencimento** (1 a 31; nos meses mais curtos vale o último dia) e a **Periodicidade**:
   - **Mensal**: cobrado todo mês;
   - **Anual**: cobrado uma vez por ano;
   - **Especial**: cobrança combinada caso a caso.
   As parcelas são criadas no [Gerador de contratos](#gerador-de-contratos), no botão **Gerar parcelas do contrato**, ou em *Financeiro › Honorários*, no botão **Novo honorário** (que já traz o valor e o dia informados aqui).
2. **Salvar** grava o honorário junto com o cadastro do cliente. Para tirar o honorário do contrato, apague o valor e salve (as cobranças já lançadas continuam).

As cobranças, as baixas e as cobranças avulsas ficam em [Financeiro › Honorários](#honorarios-e-cobrancas).

**Módulos contratados:**
1. Marque os módulos contratados: **Contabilidade**, **Fiscal**, **Folha de pagamento**, **Condomínio**, **Gerencial**.
2. **Gravar**. Se o cliente ainda não é empresa, o sistema avisa: *"Este cadastro será compartilhado com os demais módulos do Vorticis (Contábil, Fiscal, Folha, Gerencial...). Deseja continuar?"* — confirme em **Continuar**. O cliente é cadastrado como empresa nesses módulos, com o mesmo código (sequência) em todos eles — o código aparece na própria aba e na mensagem depois de gravar, com os dados da aba Dados cadastrais (com Contabilidade marcada, o plano de contas modelo é importado). Se já existir empresa com o mesmo CNPJ, ela é atualizada e passa a aparecer também nos módulos marcados.
3. Para isso, a aba Dados cadastrais precisa ter CNPJ, regime, natureza jurídica, CNAE, município IBGE, UF e início das atividades; o botão **Buscar na Receita** traz quase tudo. Só o **administrador** cadastra empresas nos módulos.

Nesta aba também fica o campo **Logo da empresa** (**Carregar logo...**, **Remover logo** e **Usar a logo nos relatórios**), igual ao de *Cadastros › Empresas*; a logo só é gravada quando o cliente já é empresa (marque um módulo e grave).

Esta aba é **o único lugar** em que se escolhe em quais módulos a empresa é usada: o Escritório gerencia tudo. Nos outros módulos o cadastro de empresas não mostra essa escolha (a empresa incluída lá fica ativa só naquele módulo e no Escritório), e eles também deixam de perguntar, ao entrar, se querem ativar empresas.

Desmarcar um módulo aqui tira a empresa da lista daquele módulo, mas não apaga nada do que já foi feito nele: basta marcar de novo para ela voltar.

## Carteira de clientes

**Para que serve:** ver todos os clientes do escritório numa só lista.
**Onde fica:** *Relatórios › Carteira de clientes*.

A tela mostra no alto os cartões de resumo (clientes ativos, honorários mensais, valores em aberto e tarefas abertas/atrasadas) e, abaixo, a lista com código, CNPJ/CPF, nome, regime, tarefas abertas, honorário mensal, honorários em aberto e contato. **Atualizar** relê os dados. Só aparecem os clientes ativos.

## Tarefas e prazos

**Para que serve:** controlar o que precisa ser feito para cada cliente, com prazo e responsável.
**Onde fica:** *Organização › Tarefas e prazos* (atalho **Ctrl+T**).

A tela mostra a **lista das tarefas** (vencimento, cliente, tarefa, responsável, prioridade, situação e repetição); a **ficha da tarefa** abre numa janela por cima da lista.

1. **Nova tarefa** abre a ficha: escolha o **Cliente** (ou deixe *tarefa interna do escritório*), preencha **Tarefa**, **Vencimento**, **Responsável**, **Prioridade**, **Situação** e, se for o caso, **Repetir** (*Todo mês* ou *Todo ano*) e os **Detalhes**.
2. **Gravar**: a tarefa entra na lista e a ficha fecha.
3. Para ver ou mudar uma tarefa, dê **duplo clique** (ou **Enter**) nela, ou selecione-a e clique em **Abrir**. **Fechar** (ou **Esc**) sai sem gravar.
4. Feita a tarefa, selecione-a e clique em **Concluir** (na lista ou na ficha). Se ela se repete, a próxima é criada sozinha com o novo vencimento (mesmo dia do mês seguinte ou do ano seguinte; no mês mais curto, o último dia).
5. **Excluir** apaga a tarefa (pede confirmação).

### Gerar as tarefas das obrigações do cliente

Com o cliente escolhido no topo, clique em **Gerar das obrigações**: o sistema consulta o *Calendário de obrigações* da empresa do cliente (DAS, DCTFWeb, EFD, FGTS Digital, eSocial, ECD, ECF e as obrigações personalizadas, conforme o regime e se há empregados) e cria uma tarefa para cada obrigação que vence no **mês de trabalho** (a faixa cinza do topo), com o vencimento, prioridade alta e o responsável escolhido na ficha (ou você).

- Não cria a mesma tarefa duas vezes (mesmo cliente, título e vencimento): clique de novo à vontade depois de mudar algo no calendário.
- Obrigações já marcadas como cumpridas no calendário ficam de fora.
- O cliente precisa ter módulos contratados (aba **Contrato** do cadastro), porque é aí que a empresa dele é criada nos demais módulos.

Use a lista no topo para ver as tarefas de um cliente ou de todos, e **Só as em aberto** para esconder as concluídas e canceladas. Tarefas vencidas e não concluídas aparecem como **ATRASADA**.

## Protocolos de documentos

**Para que serve:** registrar a entrega de documentos ao cliente (guias, livros, relatórios) e o recebimento de documentos dele, com número sequencial.
**Onde fica:** *Organização › Protocolos de documentos*.

A tela mostra a **lista dos protocolos** registrados (número, data, cliente, tipo, documento, pessoa e quem registrou).

1. Clique em **Registrar protocolo**: a ficha abre numa janela por cima da lista.
2. Informe o **Cliente**, a **Data**, o **Tipo** (*Entrega ao cliente* ou *Recebido do cliente*), o **Documento**, a **Pessoa** (quem recebeu ou entregou) e, se quiser, uma **Observação**.
3. **Registrar**: o sistema dá o próximo número do escritório, grava quem registrou e fecha a ficha. **Cancelar** (ou **Esc**) fecha sem registrar.
4. Para apagar um protocolo, selecione-o na lista e clique em **Excluir**.

## Gerador de contratos

**Para que serve:** montar o contrato de prestação de serviços contábeis com o cliente, já com os dados das partes, e exportar em PDF (com assinatura digital, se quiser) ou em Word.
**Onde fica:** *Relatórios › Gerador de contratos*.

A tela mostra a **lista dos contratos gravados**. A **ficha do contrato** abre numa janela por cima da lista: **Novo contrato**, **Abrir ficha**, duplo clique ou **Enter** a abrem; **Gravar** grava e fecha a janela, e **Cancelar**, **Esc** ou o **X** fecham sem gravar.

A ficha tem duas abas: **Condições** e **Texto do contrato**.

1. **Novo contrato**: o **Tipo** é *Cliente* (o cliente é o contratante e o escritório, o contratado).
2. O **Contratante** é o cliente escolhido no topo da tela, em **Cliente:** (para outro cliente, troque no topo). Confira o **Objeto**, informe o **Valor**, a periodicidade (*Mensal*, *Anual* ou *Parcela única*) e o **dia** do vencimento.
3. **Prazo**: em meses, **12** de padrão. O prazo preenche o fim da **vigência** (início em 01/07/2027 com 12 meses termina em 30/06/2028). Marque **Renovação automática** para o contrato se renovar sozinho por iguais períodos (veja abaixo). Informe também o índice de **Reajuste** e o **Foro** (em branco: a cidade do escritório).
4. Na aba **Texto do contrato**, **Gerar texto** monta o contrato com a qualificação das partes e as cláusulas de objeto, preço, reajuste, vigência (com a renovação automática, se marcada), obrigações, rescisão e foro. Ajuste o texto se precisar.
5. **Gravar**: o contrato recebe o próximo número do escritório e a janela fecha.
6. Selecione-o na lista da tela e exporte:
   - **Exportar PDF**: o texto e as linhas de assinatura das duas partes. Marque antes **Assinar digitalmente** para assinar o PDF com o certificado digital padrão do contador (ou do responsável), definido em *Configurações › Certificados digitais*; com certificado A3, o leitor pede o PIN.
   - **Exportar Word**: o mesmo contrato em arquivo .docx, para editar no Word ou no LibreOffice.

A lista de contratos gravados fica nesta tela (não há mais o Relatório de contratos).

### Parcelas do contrato no Financeiro
Na aba **Condições**, o quadro **Parcelas no Financeiro › Honorários** mostra quantas parcelas o contrato já lançou e até quando.
1. Em **Vencimento no**, marque **Competência (mês seguinte)** (a parcela de 03/2027 vence em abril) ou **Regime de caixa (mesmo mês)** (vence em março).
2. **Gerar parcelas do contrato** grava o contrato (com o texto, se ainda não foi gerado) e lança as parcelas do prazo a partir do mês do início: mensal, uma por mês (12 meses = 12 parcelas); anual, uma a cada 12 meses; parcela única, uma só. O sistema mostra quantas parcelas, o valor, o total e os vencimentos e pergunta se quer lançar. Cada contrato gera as parcelas uma vez só.
3. **Estender parcelas** lança mais um prazo, a partir da competência seguinte à da última parcela, com o mesmo vencimento, e estende o fim da vigência.
4. **Renovação automática**: quando vence a última parcela, o contrato lança sozinho as parcelas do prazo seguinte (ao abrir *Financeiro › Honorários*), como se você clicasse em Estender parcelas.

As parcelas aparecem em *Financeiro › Honorários* com a descrição **Honorários**. Se o contratante já tem honorário em alguma das competências, nada é lançado e o aviso mostra os meses.

Para encerrar um contrato sem perder o histórico, desmarque **Ativo** e grave. O valor dos honorários cobrados fica em [Financeiro › Honorários](#honorarios-e-cobrancas).

## Honorários e cobranças

**Para que serve:** organizar os honorários do escritório: lançar os honorários com as parcelas, as cobranças avulsas de serviços extras e registrar as baixas (recebimentos).
**Onde fica:** *Financeiro › Honorários*.

A tela mostra as cobranças com **vencimento** entre as datas escolhidas (*de* e *até*: escolha no calendário ou digite a data; o padrão é o ano todo), só do cliente escolhido no topo, em **Cliente:**. Ao abrir ou carregar a tela, os contratos com **Renovação automática** cuja última parcela já venceu lançam sozinhos as parcelas do prazo seguinte. O botão **Carregar** busca de novo as cobranças lançadas, inclusive as parcelas geradas pelos contratos. Filtre também pela **Situação** (todas, em aberto, vencidas, recebidas, canceladas) e pelo **Tipo** (honorários ou avulsas). A lista mostra o cliente, o tipo, a descrição, a parcela (1/12, 2/12...), a competência, o vencimento, o valor, a situação e a baixa; cobranças vencidas e não pagas aparecem como **VENCIDA**. A linha de totais mostra o total, o recebido, o que está em aberto e o vencido.

### Novo honorário
1. Clique em **Novo honorário**. Na janela, escolha o **Cliente** (o escolhido no topo já vem marcado; se ele tem honorário na aba Contrato, o valor e o dia vêm preenchidos).
2. Digite a **Competência** da primeira parcela (mês/ano, por exemplo 03/2027), o **Valor** (em reais) e o **Dia do vencimento**. Nos meses seguintes o vencimento fica no mesmo dia; nos meses mais curtos, no último dia (31 vira 28 ou 29 em fevereiro, 30 em abril...).
3. Em **Vencimento no**, marque uma das duas caixas:
   - **Competência (mês seguinte)**: o vencimento fica no mês seguinte ao da competência (o honorário de 03/2027 vence em abril). É o padrão.
   - **Regime de caixa (mesmo mês)**: o vencimento fica no próprio mês da competência (o honorário de 03/2027 vence em março).
   Marcar uma desmarca a outra; a escolha fica para os próximos lançamentos.
4. Escolha a **Periodicidade** (parcela única, mensal, bimestral, trimestral, semestral ou anual) e quantas **parcelas**: o sistema cria as parcelas seguintes. A **prévia** mostra cada parcela com a competência, o vencimento e o valor antes de lançar, mantendo os botões **Cancelar** e **Lançar** sempre fixos no rodapé da janela.
5. **Lançar**. Se o cliente já tem honorário em alguma das competências, nada é lançado e o aviso mostra os meses: escolha outra competência, menos parcelas, ou lance como cobrança avulsa. Cobranças excluídas ou canceladas não contam: depois de excluí-las, é só lançar de novo.

### Pagamento à vista
Quando o cliente já pagou na hora, marque **À vista, pago em** e digite a data do pagamento (dia/mês/ano). A cobrança entra uma só vez, **já recebida (baixada)**, e a data do pagamento passa a ser o vencimento. Vale para o honorário e para a cobrança avulsa.

### Cobrança avulsa
Para cobrar um serviço extra (abertura de empresa, declaração de IRPF, consultoria...): clique em **Cobrança avulsa**, escolha o cliente, descreva o serviço em **Descrição** (obrigatória), digite a competência e o valor, informe o dia do vencimento e o regime (ou marque o pagamento à vista) e, se for parcelado, a periodicidade e as parcelas. **Lançar**. O mesmo cliente pode ter várias cobranças avulsas no mesmo mês, e a janela pode ser aberta de novo quantas vezes precisar, sem fechar a tela.

### Alterar uma cobrança
Selecione a cobrança e clique em **Alterar**: corrija a **competência**, o **vencimento** (digite dia/mês/ano), o **valor** ou a **descrição** e clique em **Gravar**. Só cobranças em aberto podem ser alteradas (na recebida, estorne a baixa antes). O honorário não pode ir para uma competência em que o cliente já tem outro honorário.

### Baixas (única ou múltipla)
1. Marque a caixa de seleção (`✓`) na primeira coluna de uma ou mais cobranças em aberto (ou use **Marcar abertas** / **Desmarcar**, ou ainda **Ctrl + clique** / **Shift + clique**) e clique em **Baixar** (ou tecle **Enter** / dê duplo clique).
2. A janela traz todos os títulos em aberto marcados e soma os valores.
3. Confira **Recebido em**, preencha se houver **Juros (opcional)** e **Multa (opcional)** — eles são somados automaticamente ao **Valor recebido** (**Total recebido** na baixa múltipla, rateado proporcionalmente entre os títulos) — e, se quiser, escreva uma **Observação** (Pix, boleto, transferência...).
4. **Confirmar baixa**.

### Renegociação de parcelas em aberto
1. Marque a caixa de seleção (`✓`) de uma ou mais cobranças **em aberto** de um mesmo cliente e clique em **Renegociar**.
2. Informe, se houver, **Juros (opcional)**, **Multa (opcional)** e **Desconto (opcional)**; o sistema calcula automaticamente o **Total renegociado**.
3. Escolha a quantidade de **Parcelas** (1 a 60), o **1º vencimento**, a **Periodicidade** (mensal, quinzenal, semanal ou a cada 30 dias), a **Descrição** e a **Observação**, conferindo a prévia das novas parcelas.
4. Clique em **Confirmar renegociação**: as cobranças originais são canceladas com a anotação da renegociação e substituídas pelas novas parcelas em aberto.

**Estornar baixa** desfaz o recebimento (a cobrança volta a ficar em aberto, zerando juros e multa); **Cancelar cobrança** cancela uma cobrança em aberto.

### Reajuste anual

Uma vez por ano, no aniversário do contrato, aplique o reajuste do índice combinado (IPCA, IGP-M, INPC, salário mínimo ou outro):

1. Com o cliente escolhido no topo, informe em **Reajuste %** o percentual acumulado do índice nos últimos 12 meses (por exemplo, 4,83), escolha o índice e a data **a partir de**.
2. Clique em **Reajustar** e confirme.
3. O sistema atualiza o valor do honorário do cliente (aba **Contrato** do cadastro, com uma anotação na observação), o valor dos contratos ativos do *Gerador de contratos* e as **cobranças de honorário em aberto** com vencimento a partir da data. Cobranças já recebidas, canceladas e avulsas não mudam.

### Excluir cobranças (uma ou várias)
1. Marque as cobranças na lista: clique na primeira e use **Ctrl + clique** para marcar outras ou **Shift + clique** para marcar um intervalo.
2. Clique em **Excluir**. O sistema pergunta se quer mesmo excluir, com a quantidade e o total das cobranças marcadas.
3. Confirme. As cobranças em aberto ou canceladas são apagadas; as já recebidas ficam (estorne a baixa antes) e o aviso diz quantas ficaram.

**Boleto:** o Vorticis ainda não emite boleto. O boleto registrado exige convênio de cobrança com o banco (arquivo CNAB de remessa e retorno ou a API do banco); enquanto isso, informe ao cliente a chave PIX ou os dados bancários do escritório e registre a baixa aqui.

## Relatório de honorários

**Onde fica:** *Relatórios › Relatório de honorários*. Aparece na tela e exporta em PDF, Excel e CSV.

- Escolha o período de **vencimento** (inicial e final) e, se quiser, filtre pela **Situação** (todas, em aberto, vencidas, recebidas ou canceladas) e clique em **Gerar**.
- No alto aparecem os cartões de resumo (**Total faturado**, **Total recebido**, **Em aberto** e **Em atraso**) e, na tabela, as cobranças do cliente escolhido no topo com competência, vencimento, cliente, descrição (com a parcela), valor, juros/multa, situação, data de recebimento e valor recebido, destacando os títulos vencidos e a linha de totais.

## Parâmetros

*Cadastros › Parâmetros* traz atalhos para o cadastro de clientes, os honorários, o gerador de contratos, as tarefas e os **Menus do programa** (que ficam em *Configurações › Menus do programa*; veja [Menus do programa](02-cadastros-comuns.md#menus-do-programa)).

## Produtividade da equipe

**Para que serve:** ver quem está em dia com as tarefas.
**Onde fica:** *Relatórios › Produtividade da equipe*.

Escolha o período (pelo **vencimento** das tarefas) e clique em **Gerar**. Os cartões no alto resumem o total de tarefas do período, as concluídas no prazo, as concluídas com atraso e as atrasadas em aberto; abaixo, para cada responsável, a tabela mostra quantas tarefas venceram no período, quantas foram concluídas, quantas **no prazo** (concluídas até o dia do vencimento) e **com atraso**, as **atrasadas em aberto**, as que ainda **vão vencer** e o **% no prazo**. As tarefas canceladas ficam de fora. O relatório soma as tarefas de todos os clientes e pode ser exportado para PDF, Excel e CSV.

## Certificados digitais a vencer

**Para que serve:** renovar os certificados digitais dos clientes antes que vençam (sem certificado não há transmissão de SPED, eSocial, DCTFWeb nem emissão de notas).
**Onde fica:** *Relatórios › Certificados digitais a vencer* (somente o administrador).

Informe **Validade até** (60 dias à frente, por padrão) e clique em **Gerar**: os cartões no alto mostram quantos certificados já venceram e quantos vencem nos próximos 30 dias, e a tabela lista os certificados cadastrados em *Configurações › Certificados digitais* com a empresa, o titular, o tipo, a descrição, a validade e a situação. Os já vencidos aparecem em destaque.

