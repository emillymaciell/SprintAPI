const el = id => document.getElementById(id);
const money = new Intl.NumberFormat("pt-BR", {style:"currency", currency:"BRL"});
const formatDate = new Intl.DateTimeFormat("pt-BR", {dateStyle:"short",timeStyle:"short"});
let abridorAuth = null;
let token = "", perfil = "", catalogo = [], filtro = "", pedidoEdicao = null, produtoEdicao = null, cadastro = false, ocupado = false;
const carrinho = new Map();
const admin = () => perfil === "Administrador";
function node(tag, classes, txt) {
  const n = document.createElement(tag);
  if (classes) n.className = classes;
  if (txt !== undefined) n.textContent = txt;
  return n;
}
function acao(label, callback, classes = "btn btn-contorno btn-sm") {
  const n = node("button", classes, label); n.type = "button";
  n.addEventListener("click", () => void executar(callback, n)); return n;
}
async function executar(fn, botao) {
  if (botao) botao.disabled = true;
  try { await fn(); } catch (err) { aviso(err.message, false); }
  finally { if (botao) botao.disabled = false; }
}
function aviso(msg, sucesso = true) {
  const region = el("mensagem");
  region.hidden = false;
  region.dataset.erro = String(!sucesso);
  region.textContent = msg;
}
async function api(path, method = "GET", data) {
  const headers = {};
  if (token) headers.Authorization = "Bearer " + token;
  if (data !== undefined) headers["Content-Type"] = "application/json";
  const res = await fetch("/api/" + path, {method, headers, body:data === undefined ? undefined : JSON.stringify(data)});
  if (res.status === 204) return;
  const body = await res.json().catch(() => null);
  if (!res.ok) {
    if (res.status === 401 && token && !path.startsWith("auth/")) { encerrar(); modoAuth(false); }
    const msg = body?.errors ? Object.values(body.errors).flat().join(" ") : body?.detail;
    throw new Error(msg || ({401:"Entre novamente para continuar.",403:"Você não tem permissão para esta ação.",404:"Registro não encontrado."})[res.status] || "A requisição falhou (HTTP " + res.status + ").");
  }
  return body;
}
const fotos = {
  "hambúrguer da casa": "hamburguer",
  "sanduíche de frango": "sanduiche",
  "suco de maracujá": "maracuja",
  "chá gelado": "cha"
};
function vitrine() {
  const raiz = el("vitrine");
  const visiveis = catalogo.filter(p => !filtro || p.categoria === filtro);
  const fragmento = new DocumentFragment();
  if (!visiveis.length) fragmento.append(node("p", "texto-secundario", "Nenhum item disponível nesta categoria."));
  for (const p of visiveis) {
    const card = node("article", "produto");
    const foto = fotos[p.nome.toLocaleLowerCase("pt-BR").trim()];
    if (foto) {
      const moldura = node("div", "produto-foto");
      moldura.dataset.foto = foto;
      const img = new Image(720, 480);
      img.src = "/img/" + foto + ".jpg";
      img.alt = "";
      img.dataset.source = "stand-in";
      img.dataset.subject = p.nome;
      img.loading = "lazy";
      img.decoding = "async";
      moldura.append(img);
      card.append(moldura);
    }
    const corpo = node("div", "produto-corpo");
    const adicionar = acao("Adicionar ao carrinho", () => mudar(p.id, 1), "btn botao-principal");
    adicionar.setAttribute("aria-label", "Adicionar ao carrinho: " + p.nome);
    corpo.append(node("span", "produto-categoria", p.categoria), node("h3", "", p.nome),
      node("p", "produto-preco", money.format(p.preco)), adicionar);
    card.append(corpo);
    fragmento.append(card);
  }
  raiz.replaceChildren(fragmento);
  el("menu-estado").textContent = visiveis.length + (visiveis.length === 1 ? " item no cardápio." : " itens no cardápio.");
}
async function menu() {
  catalogo = await api("produtos"); vitrine(); desenharCarrinho();
  if (admin()) await listarAdmin();
}
function mudar(id, delta) {
  const novo = (carrinho.get(id) || 0) + delta;
  if (novo > 50) throw new Error("O limite é 50 unidades por produto.");
  if (novo > 0) carrinho.set(id, novo); else carrinho.delete(id);
  desenharCarrinho();
  const p = catalogo.find(x => x.id === id);
  el("sacola-estado").textContent = novo > 0
    ? (p?.nome || "Item") + ": " + novo + (novo === 1 ? " unidade na sacola." : " unidades na sacola.")
    : (p?.nome || "Item") + " removido da sacola.";
}
function desenharCarrinho() {
  const raiz = el("carrinho-itens");
  const foco = raiz.contains(document.activeElement) ? document.activeElement.dataset.controle : null;
  raiz.replaceChildren();
  let total = 0, unidades = 0, faltando = false;
  if (!carrinho.size) raiz.append(node("p", "sacola-vazia mb-0", "Sua sacola está vazia. Adicione algo do cardápio."));
  for (const [id, qtd] of carrinho) {
    const p = catalogo.find(x => x.id === id);
    unidades += qtd;
    if (p) total += qtd * p.preco; else faltando = true;
    const linha = node("div", "linha-item");
    const qtds = node("div", "d-flex align-items-center gap-2 mt-1");
    const menos = acao("−", () => mudar(id, -1)), mais = acao("+", () => mudar(id, 1));
    menos.setAttribute("aria-label", "Remover uma unidade de " + (p?.nome || "produto indisponível"));
    mais.setAttribute("aria-label", "Adicionar uma unidade de " + (p?.nome || "produto indisponível"));
    mais.disabled = !p;
    const remover = acao("Remover", () => mudar(id, -qtd), "btn btn-link btn-sm");
    remover.setAttribute("aria-label", "Remover " + (p?.nome || "produto indisponível") + " da sacola");
    menos.dataset.controle = id + "-menos";
    mais.dataset.controle = id + "-mais";
    remover.dataset.controle = id + "-remover";
    qtds.append(menos, node("span", "fw-bold", qtd), mais, remover);
    linha.append(node("strong", "", p?.nome || "Produto indisponível"), qtds); raiz.append(linha);
  }
  el("subtotal").textContent = money.format(total);
  el("sacola-contagem").textContent = unidades;
  el("finalizar").disabled = !token || !carrinho.size || ocupado || faltando;
  el("finalizar").textContent = ocupado ? "Salvando…" : pedidoEdicao ? "Salvar alterações" : "Finalizar pedido";
  el("requisito-login").textContent = !token ? "Entre na sua conta para finalizar."
    : faltando ? "Remova os itens indisponíveis antes de finalizar." : "O total é confirmado ao finalizar.";
  el("login-sacola").hidden = !!token;
  el("sair-edicao").hidden = !pedidoEdicao;
  if (foco) {
    const alvo = raiz.querySelector('[data-controle="' + foco + '"]:not(:disabled)') || el("sacola-titulo");
    alvo.focus({preventScroll:true});
  }
}
function limparEdicao() { carrinho.clear(); pedidoEdicao = null; desenharCarrinho(); }
function estadoAuth() {
  el("conta").textContent = token ? "Sair" : "Entrar";
  el("gestao").hidden = !admin();
  desenharCarrinho();
  if (!token) {
    el("tabela-pedidos").hidden = true; el("historico-vazio").hidden = false;
    el("historico-vazio").textContent = "Entre para consultar seus pedidos.";
  }
}
function encerrar() {
  token = ""; perfil = ""; limparEdicao(); limparProduto(); estadoAuth();
}
function modoAuth(registro) {
  cadastro = registro;
  el("auth-erro").hidden = true;
  el("auth-titulo").textContent = el("auth-confirma").textContent = registro ? "Criar conta" : "Entrar";
  el("alternar-auth").textContent = registro ? "Já tenho conta" : "Criar conta";
  el("senha").autocomplete = registro ? "new-password" : "current-password";
  if (!el("dialogo").open) {
    abridorAuth = document.activeElement;
    el("dialogo").showModal();
  }
}
async function historico() {
  if (!token) return;
  const dados = await api("pedidos"), tabela = el("tabela-pedidos"), corpo = tabela.tBodies[0];
  el("historico-vazio").hidden = dados.length > 0;
  el("historico-vazio").textContent = "Ainda não há pedidos.";
  tabela.hidden = !dados.length; corpo.replaceChildren();
  for (const p of dados) {
    const tr = node("tr");
    tr.setAttribute("role","row");
    const celula = (nome, texto, classes) => {
      const td = node("td", classes, texto);
      td.setAttribute("role","cell");
      td.dataset.coluna = nome;
      return td;
    };
    const ações = celula("Ações", undefined, "acoes-pedido");
    const situacao = celula("Situação");
    const marca = node("span", "estado");
    marca.dataset.estado = p.situacao;
    const simbolo = node("span", "", p.situacao === "Cancelado" ? "×" : p.situacao === "Concluido" ? "✓" : "•");
    simbolo.setAttribute("aria-hidden","true");
    marca.append(simbolo, node("span", "", p.situacao === "Concluido" ? "Concluído" : p.situacao));
    situacao.append(marca);
    tr.append(celula("Pedido", "#" + p.id + " · " + formatDate.format(new Date(p.criadoEm))),
      celula("Itens", p.itens.map(i => i.quantidade + "× " + i.nome).join(", ")),
      situacao, celula("Total", money.format(p.total), "fw-bold total-pedido"), ações);
    if (p.situacao === "Recebido") {
      ações.append(acao("Editar", () => {
        limparEdicao(); pedidoEdicao = p.id; for (const i of p.itens) carrinho.set(i.produtoId,i.quantidade);
        desenharCarrinho(); el("finalizar").scrollIntoView({block:"center"});
      }), " ", acao("Cancelar", async () => {
        if (!window.confirm("Cancelar o pedido #" + p.id + "?")) return;
        await api("pedidos/" + p.id, "DELETE"); if (pedidoEdicao === p.id) limparEdicao();
        aviso("Pedido cancelado."); await historico();
      }));
      if (admin()) ações.append(" ", acao("Concluir", async () => {
        await api("pedidos/" + p.id + "/situacao", "PUT", {situacao:"Concluido"}); await historico();
      }));
    } else {
      const fim = node("span", "acao-encerrada", p.situacao === "Cancelado" ? "Pedido cancelado" : "Pedido concluído");
      fim.dataset.encerrado = p.situacao;
      ações.append(fim);
    }
    corpo.append(tr);
  }
}
function limparProduto() {
  produtoEdicao = null; el("produto-form").reset();
  el("salvar-produto").textContent = "Cadastrar"; el("limpar-produto").hidden = true;
}
async function listarAdmin() {
  const lista = await api("produtos?incluirInativos=true"), corpo = el("produtos-admin");
  corpo.replaceChildren();
  for (const p of lista) {
    const tr = node("tr"), ações = node("td");
    tr.append(node("td", "", p.nome + (p.ativo ? "" : " (inativo)")), node("td", "", p.categoria),
      node("td", "", money.format(p.preco)), ações);
    if (p.ativo) ações.append(acao("Editar", () => {
      produtoEdicao = p.id; el("nome").value = p.nome; el("categoria").value = p.categoria; el("preco").value = p.preco;
      el("salvar-produto").textContent = "Salvar"; el("limpar-produto").hidden = false; el("nome").focus();
    }), " ", acao("Excluir", async () => {
      if (!window.confirm("Retirar “" + p.nome + "” do cardápio?")) return;
      await api("produtos/" + p.id, "DELETE"); if (produtoEdicao === p.id) limparProduto();
      aviso("Produto retirado. Pedidos anteriores foram preservados."); await menu();
    }));
    else ações.textContent = "Produto inativo";
    corpo.append(tr);
  }
}
el("conta").onclick = () => token ? encerrar() : modoAuth(false);
el("login-sacola").onclick = () => modoAuth(false);
el("fechar").onclick = () => el("dialogo").close();
el("mostrar-senha").onclick = () => {
  const visivel = el("senha").type === "password";
  el("senha").type = visivel ? "text" : "password";
  el("mostrar-senha").textContent = visivel ? "Ocultar" : "Mostrar";
};
el("dialogo").addEventListener("close", () => {
  el("senha").value = "";
  el("senha").type = "password";
  el("mostrar-senha").textContent = "Mostrar";
});
el("alternar-auth").onclick = () => modoAuth(!cadastro);
el("auth-form").onsubmit = async e => {
  e.preventDefault(); el("auth-confirma").disabled = true; el("auth-erro").hidden = true;
  const dto = {email:el("email").value, senha:el("senha").value};
  try {
    if (cadastro) await api("auth/registrar", "POST", dto);
    const sessao = await api("auth/login", "POST", dto);
    token = sessao.token; perfil = sessao.perfil; el("dialogo").close(); estadoAuth(); aviso("Você entrou.");
    if (!el("finalizar").disabled && abridorAuth?.id === "login-sacola") el("finalizar").focus({preventScroll:true});
    await executar(() => Promise.all([menu(),historico()]));
  } catch (err) {
    el("auth-erro").hidden = false;
    el("auth-erro").textContent = err.message;
    el("auth-erro").focus();
  }
  finally { el("auth-confirma").disabled = false; }
};
document.querySelectorAll("[data-filtro]").forEach(b => b.onclick = () => {
  filtro = b.dataset.filtro;
  document.querySelectorAll("[data-filtro]").forEach(x => x.setAttribute("aria-pressed", String(x === b))); vitrine();
});
el("sair-edicao").onclick = limparEdicao;
el("limpar-produto").onclick = limparProduto;
el("finalizar").onclick = () => {
  if (!token || ocupado || !carrinho.size || el("finalizar").disabled) return;
  ocupado = true; desenharCarrinho();
  void executar(async () => {
    try {
      const itens = Array.from(carrinho, ([produtoId, quantidade]) => ({produtoId,quantidade}));
      const p = await api("pedidos" + (pedidoEdicao ? "/" + pedidoEdicao : ""), pedidoEdicao ? "PUT" : "POST", {itens});
      limparEdicao(); aviso("Pedido #" + p.id + " salvo. Total confirmado: " + money.format(p.total) + ".");
      await historico();
    } finally { ocupado = false; desenharCarrinho(); }
  });
};
el("produto-form").onsubmit = e => {
  e.preventDefault();
  void executar(async () => {
    const produto = {nome:el("nome").value, categoria:el("categoria").value, preco:Number(el("preco").value)};
    await api("produtos" + (produtoEdicao ? "/" + produtoEdicao : ""), produtoEdicao ? "PUT" : "POST", produto);
    limparProduto(); aviso("Cardápio atualizado."); await menu();
  }, el("salvar-produto"));
};
desenharCarrinho(); estadoAuth(); void executar(menu);
