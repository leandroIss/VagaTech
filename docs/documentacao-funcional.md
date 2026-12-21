# VagaTech: documentação funcional

## 1. Objetivo do sistema

Conectar **proprietários de espaços comerciais ociosos** a **empreendedores que procuram um ponto** para vender,
divulgar ou atender. O proprietário transforma metros quadrados parados em receita. O empreendedor encontra um ponto com
**dados objetivos**: fluxo diário de pessoas, metragem, valor mensal e a data em que o espaço fica livre.

## 2. Perfis

| Perfil | O que faz |
|---|---|
| **Visitante** | Navega pelos espaços, usa a calculadora de valor, vê os planos e envia mensagem de contato |
| **Usuário** (proprietário e/ou locatário) | Todo usuário pode anunciar espaços e reservar espaços de outras pessoas |
| **Admin** | Pode apagar qualquer anúncio (moderação) |

## 3. Modelo de negócio

| | **Free** | **Pro** |
|---|---|---|
| Espaços ativos | 1 | Ilimitados |
| Taxa sobre cada reserva fechada | **10%** | **7%** (3 pontos a menos) |
| Destaque | Compra avulsa (7, 15 ou 30 dias), 1 por vez | Incluso, até 3 ao mesmo tempo, com prioridade na ordem |
| Selo "Verificado" | Não | Sim |
| Preço | Grátis | Mensal ou anual com desconto |

Fontes de receita da plataforma: assinaturas Pro, taxa sobre reservas e destaques avulsos.
Valores (taxas, preços, limites e prazos) são configuráveis sem alterar o código.

## 4. Regras de negócio

| Código | Regra |
|---|---|
| RN01 | Cadastro com e-mail único, senha de 8 a 72 caracteres e aceite obrigatório dos Termos e da Política de Privacidade. A conta nasce no plano Free |
| RN02 | **Limite Free**: no plano gratuito só é possível ter **1 espaço ativo**. Ao tentar cadastrar o segundo, o sistema bloqueia (`403`) e sugere o upgrade |
| RN03 | O Pro permite espaços ilimitados e exibe o selo de verificado |
| RN04 | **Upgrade** (simulado): cria a assinatura, ativa o Pro e registra o provedor e a referência do pagamento, pronto para o webhook de um gateway. Cancelar a renovação mantém o Pro até o fim do período pago |
| RN05 | **Reserva**: duração de **2 a 4 meses inteiros**, início a partir de hoje, o proprietário não reserva o próprio espaço e **não pode haver sobreposição** com outra reserva pendente ou confirmada do mesmo espaço (overbooking) |
| RN06 | **Financeiro**: bruto = valor mensal × meses. Taxa = bruto × percentual do plano do proprietário (10% ou 7%), arredondada para centavos. Líquido = bruto menos taxa. Esses valores ficam gravados na reserva |
| RN07 | **Fluxo da reserva**: nasce *Pendente*. O proprietário *confirma* ou *recusa*. O locatário pode *cancelar* enquanto estiver pendente, ou depois de confirmada se o contrato ainda não começou. Pendente e confirmada bloqueiam o período |
| RN08 | **Destaque**: só o dono, com o espaço ativo. Pro: incluso, até 3 ao mesmo tempo. Free: compra avulsa, 1 por vez. Na listagem aparecem primeiro os destacados, os de proprietários Pro antes dos Free, depois os mais recentes |
| RN09 | **Exclusão lógica**: apagar um anúncio apenas o desativa (o histórico financeiro permanece). Não é possível apagar com reservas em andamento |
| RN10 | **Disponibilidade** calculada pelas reservas: *Disponível agora*, *Vagando em breve* (contrato atual termina em até 30 dias) e *Ocupado*. Reservas em sequência contam como uma ocupação contínua |
| RN11 | **Valor sugerido**: R$ 75 por m² mais R$ 0,90 por pessoa/dia, arredondado para a dezena. O proprietário pode ajustar |
| RN12 | **Segurança de acesso**: cada usuário só edita, apaga, destaca ou responde reservas dos **seus próprios** espaços. O identificador do usuário vem sempre do token de login |

## 5. Funcionalidades principais

| Tela | O que o usuário faz |
|---|---|
| **Home** | Entende a proposta, simula quanto o espaço pode render, vê números da plataforma, espaços em destaque e os planos. Os botões levam direto ao cadastro |
| **Espaços** | Busca por texto, tipo e valor máximo, filtra por disponibilidade e carrega mais resultados |
| **Detalhe do espaço** | Vê foto, dados, quem anunciou e os períodos já reservados. Escolhe início e duração, vê o total e solicita a reserva |
| **Planos** | Compara Free e Pro (mensal ou anual) e assina o Pro. Vê os preços do destaque avulso |
| **Criar conta / Entrar** | Cadastro e login. Volta à página de origem depois de entrar |
| **Anunciar espaço** | Cadastra o ponto com valor sugerido automaticamente. Ao bater no limite do Free, é levado ao upgrade |
| **Painel** | Vê faturamento líquido, taxas, reservas ativas e pendentes, plano e uso. Confirma ou recusa pedidos, destaca e apaga anúncios, acompanha e cancela as próprias reservas |
| **Contato** | Envia mensagem à equipe |
| **Termos e Privacidade** | Documentos legais (LGPD) |

## 6. Fluxo principal: da busca à reserva

1. O empreendedor encontra um espaço e abre o detalhe.
2. Escolhe a data de início e a duração (2 a 4 meses) e solicita a reserva (precisa estar logado).
3. O sistema valida o período contra outras reservas e calcula bruto, taxa e líquido.
4. O proprietário vê o pedido no painel e **confirma** ou **recusa**.
5. Confirmada, a reserva passa a contar no faturamento do proprietário e o período fica bloqueado.

## 7. Mensagens e códigos de erro (para o front)

| Código | Quando ocorre |
|---|---|
| `LIMITE_PLANO_FREE` | Free tentando anunciar o 2º espaço |
| `PERIODO_INDISPONIVEL` | Reserva sobrepõe outra |
| `PROPRIO_ESPACO` | Tentativa de reservar o próprio espaço |
| `RESERVAS_FUTURAS` | Apagar espaço com reservas em andamento |
| `LIMITE_DESTAQUES` / `JA_DESTACADO` | Limite de destaques ou espaço já destacado |
| `JA_E_PRO` | Upgrade de quem já é Pro |
| `EMAIL_JA_CADASTRADO`, `CREDENCIAIS_INVALIDAS` | Cadastro e login |
| `VALIDACAO` | Dados inválidos (erros por campo) |

## 8. Glossário

**Fluxo diário**: estimativa de pessoas que passam pelo espaço por dia. **Overbooking**: duas reservas no mesmo espaço e período.
**Soft delete**: exclusão lógica. **Snapshot financeiro**: valores gravados na reserva no momento da criação.
