#!/usr/bin/env bash
# Teste do fluxo completo da API com curl: saúde, login, cadastros, empréstimo, consulta pública, devolução,
# tempo médio, reserva e casos negativos. Sai com código diferente de zero no primeiro passo que falhar.
#
# Uso, na raiz do projeto, com a API no ar (ver a seção "Teste do fluxo com curl" do README.md):
#   ADMIN_USUARIO=... ADMIN_SENHA=... scripts/teste-fluxo-curl.sh
#
# Variáveis:
#   BASE_URL              padrão http://localhost:8080
#   ADMIN_USUARIO         obrigatória
#   ADMIN_SENHA           obrigatória
#   TESTAR_LIMITE_LOGIN=1 executa o teste de limite de login (429). Consome a cota de 15 minutos do IP.

set -euo pipefail

BASE_URL="${BASE_URL:-http://localhost:8080}"
BASE_URL="${BASE_URL%/}"

PASSO=0
TOKEN=""
CORPO=""
STATUS_OBTIDO=""
TMP=""

# Cores só quando a saída vai para um terminal; em arquivo ou pipe, o texto sai sem códigos ANSI.
if [[ -t 1 ]]; then
  VERDE=$'\033[32m'
  VERMELHO=$'\033[31m'
  AMARELO=$'\033[33m'
  CIANO=$'\033[36m'
  NEGRITO=$'\033[1m'
  RESET=$'\033[0m'
else
  VERDE="" VERMELHO="" AMARELO="" CIANO="" NEGRITO="" RESET=""
fi

falhar() {
  printf '%bFALHA:%b %s\n' "$VERMELHO$NEGRITO" "$RESET$VERMELHO" "$1" >&2
  printf '%b' "$RESET" >&2
  exit 1
}

secao() {
  printf '\n%b== %s ==%b\n' "$NEGRITO$CIANO" "$1" "$RESET"
}

verificar_ambiente() {
  local dependencia
  for dependencia in curl jq; do
    if ! command -v "$dependencia" >/dev/null 2>&1; then
      falhar "dependência '$dependencia' não encontrada no PATH; instale-a antes de rodar o script"
    fi
  done
  : "${ADMIN_USUARIO:?defina ADMIN_USUARIO com o nome do administrador}"
  : "${ADMIN_SENHA:?defina ADMIN_SENHA com a senha do administrador}"
  # Exportadas para o jq ler pelo ambiente (corpo_login), sem expor a senha nos argumentos de processo.
  export ADMIN_USUARIO ADMIN_SENHA
}

# Monta JSON com jq, escapando os valores: json --arg nome valor '{nome: $nome}'.
json() {
  jq -cn "$@"
}

# Corpo do login. A senha vai pelo ambiente do jq, não pelos argumentos: argumentos ficam visíveis em ps.
corpo_login() {
  LOGIN_USUARIO="$1" LOGIN_SENHA="$2" jq -cn '{usuario: env.LOGIN_USUARIO, senha: env.LOGIN_SENHA}'
}

# Faz a requisição e confere o status. Aceita uma lista de status separados por vírgula, como 401,429.
# Guarda o status em STATUS_OBTIDO e o corpo em CORPO; os cabeçalhos ficam em $TMP/cabecalhos.
esperar() {
  local esperado="$1" metodo="$2" caminho="$3" dados="${4-}"
  local -a args=(-sS --max-time 30 -X "$metodo" -o "$TMP/corpo" -D "$TMP/cabecalhos" -w '%{http_code}')

  if [[ -n "$TOKEN" ]]; then
    args+=(-H "Authorization: Bearer $TOKEN")
  fi
  if [[ -n "$dados" ]]; then
    # O corpo vai por arquivo no diretório temporário privado, não como argumento do curl.
    printf '%s' "$dados" > "$TMP/dados"
    args+=(-H 'Content-Type: application/json' --data-binary "@$TMP/dados")
  fi

  rm -f "$TMP/corpo" "$TMP/cabecalhos"
  STATUS_OBTIDO=$(curl "${args[@]}" "$BASE_URL$caminho") || STATUS_OBTIDO="000"
  # Sem resposta (API fora do ar), os arquivos não existem: o corpo fica vazio em vez de quebrar o script.
  CORPO=$(cat "$TMP/corpo" 2>/dev/null || true)
  PASSO=$((PASSO + 1))

  if [[ ",$esperado," == *",$STATUS_OBTIDO,"* ]]; then
    printf '[%02d] %s %s: esperado %s, obtido %s %bOK%b\n' "$PASSO" "$metodo" "$caminho" "$esperado" "$STATUS_OBTIDO" "$VERDE" "$RESET"
    return 0
  fi

  printf '[%02d] %s %s: esperado %s, obtido %s %bFALHA%b\n' "$PASSO" "$metodo" "$caminho" "$esperado" "$STATUS_OBTIDO" "$VERMELHO" "$RESET" >&2
  printf 'Resposta: %s\n' "$CORPO" >&2
  falhar "passo $PASSO ($metodo $caminho) retornou HTTP $STATUS_OBTIDO, esperado $esperado"
}

# Lê um campo do corpo da última resposta. Falha se o campo não existir ou for null.
extrair() {
  printf '%s' "$CORPO" | jq -er "$1" 2>/dev/null || falhar "resposta sem o campo $1: $CORPO"
}

# Confere uma condição jq sobre o corpo da última resposta. Argumentos extras vão para jq, como --arg.
verificar() {
  local descricao="$1"
  shift
  if printf '%s' "$CORPO" | jq -e "$@" >/dev/null 2>&1; then
    printf '     %bOK%b: %s\n' "$VERDE" "$RESET" "$descricao"
  else
    falhar "$descricao (resposta: $CORPO)"
  fi
}

digito_verificador() {
  local base="$1" peso="$2" soma=0 i resto
  for ((i = 0; i < ${#base}; i++)); do
    soma=$((soma + ${base:i:1} * (peso - i)))
  done
  resto=$((soma % 11))
  if ((resto < 2)); then
    echo 0
  else
    echo $((11 - resto))
  fi
}

# CPF com dígitos verificadores, conforme backend/src/Domain/Catalogo/Cpf.cs.
gerar_cpf() {
  local base="" i d1 d2
  while :; do
    base=""
    for ((i = 0; i < 9; i++)); do
      base+=$((RANDOM % 10))
    done
    # O domínio rejeita CPFs com todos os dígitos iguais.
    if [[ ! "$base" =~ ^(.)\1{8}$ ]]; then
      break
    fi
  done
  d1=$(digito_verificador "$base" 10)
  d2=$(digito_verificador "$base$d1" 11)
  printf '%s%s%s\n' "$base" "$d1" "$d2"
}

# ISBN-13 com dígito verificador, conforme backend/src/Domain/Catalogo/Isbn.cs.
gerar_isbn() {
  local base="978" i soma=0 dv
  for ((i = 0; i < 9; i++)); do
    base+=$((RANDOM % 10))
  done
  for ((i = 0; i < 12; i++)); do
    soma=$((soma + ${base:i:1} * (i % 2 == 0 ? 1 : 3)))
  done
  dv=$(((10 - soma % 10) % 10))
  printf '%s%s\n' "$base" "$dv"
}

gerar_uuid() {
  if [[ -r /proc/sys/kernel/random/uuid ]]; then
    cat /proc/sys/kernel/random/uuid
  else
    uuidgen | tr '[:upper:]' '[:lower:]'
  fi
}

data_dias_atras() {
  date -d "-$1 days" +%F 2>/dev/null || date -v-"$1"d +%F
}

fluxo_feliz() {
  local cpf_leitor cpf_reserva isbn livro_id exemplar_id leitor_id emprestimo_id
  local leitor_reserva_id reserva_id emprestimo2_id emprestimo3_id inicio fim

  secao "Saúde e autenticação"
  esperar 200 GET /health
  esperar 200 POST /auth/login "$(corpo_login "$ADMIN_USUARIO" "$ADMIN_SENHA")"
  TOKEN=$(extrair .token)

  secao "Cadastros"
  isbn=$(gerar_isbn)
  cpf_leitor=$(gerar_cpf)
  esperar 201 POST /livros "$(json --arg titulo "Livro de teste curl" --arg autor "Autor de teste" \
    --arg isbn "$isbn" '{titulo: $titulo, autor: $autor, isbn: $isbn}')"
  livro_id=$(extrair .id)
  esperar 201 POST "/livros/$livro_id/exemplares"
  exemplar_id=$(extrair .id)
  esperar 201 POST /leitores "$(json --arg nome "Leitor de teste" --arg cpf "$cpf_leitor" \
    '{nome: $nome, cpf: $cpf}')"
  leitor_id=$(extrair .id)

  secao "Empréstimo, consulta pública e devolução"
  esperar 201 POST /emprestimos "$(json --arg exemplarId "$exemplar_id" --arg leitorId "$leitor_id" \
    '{exemplarId: $exemplarId, leitorId: $leitorId}')"
  emprestimo_id=$(extrair .id)
  esperar 200 GET "/consulta/emprestimos?cpf=$cpf_leitor"
  verificar "a consulta lista o empréstimo como ativo" --arg id "$emprestimo_id" \
    '.emprestimos | any(.id == $id and .status == "ativo")'
  esperar 200 POST /emprestimos/devolucoes "$(json --arg exemplarId "$exemplar_id" '{exemplarId: $exemplarId}')"
  verificar "a devolução referencia o empréstimo" --arg id "$emprestimo_id" '.emprestimoId == $id'

  secao "Tempo médio"
  inicio=$(data_dias_atras 30)
  fim=$(date +%F)
  esperar 200 GET "/emprestimos/tempo-medio?inicio=$inicio&fim=$fim"
  verificar "o tempo médio informa a quantidade" '.quantidade | type == "number"'

  secao "Reserva: criar, consultar, atender pela devolução e retirar"
  cpf_reserva=$(gerar_cpf)
  esperar 201 POST /leitores "$(json --arg nome "Leitor da reserva" --arg cpf "$cpf_reserva" \
    '{nome: $nome, cpf: $cpf}')"
  leitor_reserva_id=$(extrair .id)
  # Novo empréstimo do único exemplar, para que o próximo leitor precise entrar na fila.
  esperar 201 POST /emprestimos "$(json --arg exemplarId "$exemplar_id" --arg leitorId "$leitor_id" \
    '{exemplarId: $exemplarId, leitorId: $leitorId}')"
  emprestimo2_id=$(extrair .id)
  esperar 201 POST /reservas "$(json --arg livroId "$livro_id" --arg leitorId "$leitor_reserva_id" \
    '{livroId: $livroId, leitorId: $leitorId}')"
  reserva_id=$(extrair .id)
  esperar 200 GET "/reservas/$reserva_id"
  verificar "a reserva está ativa na fila" '.estado == "ativa"'
  esperar 200 POST /emprestimos/devolucoes "$(json --arg exemplarId "$exemplar_id" '{exemplarId: $exemplarId}')"
  esperar 200 GET "/reservas/$reserva_id"
  verificar "a devolução atende a reserva com o mesmo exemplar" --arg ex "$exemplar_id" \
    '.estado == "atendida" and .exemplarId == $ex'
  esperar 201 POST "/reservas/$reserva_id/retirada"
  emprestimo3_id=$(extrair .id)
  esperar 200 GET "/reservas/$reserva_id"
  verificar "a retirada conclui a reserva" '.estado == "concluida"'

  printf '\n%bFluxo feliz concluído%b (empréstimos: %s, %s).\n' "$VERDE" "$RESET" "$emprestimo2_id" "$emprestimo3_id"
}

casos_negativos() {
  secao "Casos negativos"
  esperar 401 POST /auth/login "$(corpo_login "$ADMIN_USUARIO" "senha-invalida-$RANDOM")"
  esperar 404 POST /emprestimos "$(json --arg exemplarId "$(gerar_uuid)" --arg leitorId "$(gerar_uuid)" \
    '{exemplarId: $exemplarId, leitorId: $leitorId}')"
  esperar 404 GET "/consulta/emprestimos?cpf=$(gerar_cpf)"
}

# Envia senhas erradas até o login responder 429. Ele deve aparecer até a sexta tentativa da janela.
testar_limite_login() {
  local i
  for i in 1 2 3 4 5 6; do
    esperar 401,429 POST /auth/login "$(corpo_login "$ADMIN_USUARIO" "senha-invalida")"
    if [[ "$STATUS_OBTIDO" == "429" ]]; then
      grep -qi '^retry-after:' "$TMP/cabecalhos" || falhar "login respondeu 429 sem o cabeçalho Retry-After"
      printf '     %bOK%b: 429 com Retry-After\n' "$VERDE" "$RESET"
      return 0
    fi
  done
  falhar "o login não respondeu 429 em 6 tentativas"
}

main() {
  verificar_ambiente
  TMP=$(mktemp -d)
  trap 'rm -rf "$TMP"' EXIT

  echo "Alvo: $BASE_URL"
  fluxo_feliz
  casos_negativos

  if [[ "${TESTAR_LIMITE_LOGIN:-0}" == "1" ]]; then
    secao "Limite de login"
    testar_limite_login
  else
    printf '\n%bTeste de limite de login (429) não executado: defina TESTAR_LIMITE_LOGIN=1 para rodá-lo.%b\n' "$AMARELO" "$RESET"
  fi

  printf '\n%bTodos os passos passaram:%b %s requisições conferidas.\n' "$VERDE$NEGRITO" "$RESET" "$PASSO"
}

if [[ "${BASH_SOURCE[0]}" == "$0" ]]; then
  main "$@"
fi
