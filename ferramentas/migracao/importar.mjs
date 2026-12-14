// Importa o backup (GET /api/filmes) para outra instância da API.
// Uso: API_URL=https://... node importar.mjs filmes-backup.json
// A senha do admin vem da variável ADMIN_SENHA ou é pedida na hora.
import { readFile } from 'node:fs/promises';
import { createInterface } from 'node:readline/promises';

const api = process.env.API_URL ?? 'http://localhost:5000';
const arquivo = process.argv[2] ?? 'filmes-backup.json';
const { itens } = JSON.parse(await readFile(new URL(arquivo, import.meta.url), 'utf8'));

let senha = process.env.ADMIN_SENHA;
if (!senha) {
  const rl = createInterface({ input: process.stdin, output: process.stdout });
  senha = await rl.question('Senha do admin: ');
  rl.close();
}

const login = await fetch(`${api}/api/auth/entrar`, {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({ senha })
});
if (!login.ok) throw new Error(`Login falhou (${login.status})`);
const cookie = login.headers.getSetCookie().map(c => c.split(';')[0]).join('; ');

// Mais antigos primeiro: preserva a ordem de "adicionados recentemente"
for (const f of [...itens].sort((a, b) => a.id - b.id)) {
  const resposta = await fetch(`${api}/api/filmes`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', Cookie: cookie },
    body: JSON.stringify({
      titulo: f.titulo, tituloOriginal: f.tituloOriginal, ano: f.ano, sinopse: f.sinopse,
      posterPath: f.posterPath, generos: f.generos, tmdbId: f.tmdbId, status: f.status,
      nota: f.nota, review: f.review, dataAssistido: f.dataAssistido
    })
  });
  const situacao = resposta.status === 201 ? '✓' : resposta.status === 409 ? '↷ já existia' : `✗ ${resposta.status}`;
  console.log('   ', situacao, f.titulo);
}
