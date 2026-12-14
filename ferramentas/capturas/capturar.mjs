// Gera os prints (PNG) e as demonstrações (GIF) da Filmoteca para o README.
// Pré-requisito: API rodando na porta 5000 e front na 4200.
// Uso: npm run capturar
import { chromium } from 'playwright';
import { execFileSync } from 'node:child_process';
import { mkdir, rm } from 'node:fs/promises';
import path from 'node:path';

const BASE = process.env.BASE_URL ?? 'http://localhost:4200';
const SAIDA = path.resolve(import.meta.dirname, '../../docs/prints');
const VIDEOS = path.resolve(import.meta.dirname, 'videos');
const viewport = { width: 1440, height: 900 };

const pausa = (page, ms = 1200) => page.waitForTimeout(ms);

// Espera as imagens visíveis (pôsteres) terminarem de carregar, com limite de 8 s
async function esperarImagens(page) {
  await page.waitForLoadState('networkidle', { timeout: 10_000 }).catch(() => {});
  await page.evaluate(() => Promise.race([
    Promise.all([...document.images]
      .filter(img => !img.complete && img.getBoundingClientRect().top < innerHeight)
      .map(img => new Promise(ok => { img.onload = img.onerror = ok; }))),
    new Promise(ok => setTimeout(ok, 8000))
  ]));
}

async function print(page, nome, opcoes = {}) {
  await esperarImagens(page);
  await pausa(page, 500);
  await page.screenshot({ path: path.join(SAIDA, `${nome}.png`), ...opcoes });
  console.log(`✓ ${nome}.png`);
}

// Grava um vídeo do roteiro e converte para GIF otimizado (paleta própria, 960 px, 10 fps)
async function gravarGif(nome, roteiro) {
  const context = await browser.newContext({
    viewport, locale: 'pt-BR', recordVideo: { dir: VIDEOS, size: viewport }
  });
  const page = await context.newPage();
  let retorno;
  try {
    retorno = await roteiro(page);
  } finally {
    await context.close();
  }

  const video = await page.video().path();
  execFileSync('ffmpeg', [
    '-y', '-loglevel', 'error', '-ss', '0.8', '-i', video,
    '-vf', 'fps=10,scale=960:-1:flags=lanczos,split[a][b];' +
           '[a]palettegen=max_colors=128:stats_mode=diff[p];' +
           '[b][p]paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle',
    path.join(SAIDA, `${nome}.gif`)
  ]);
  console.log(`✓ ${nome}.gif`);
  return retorno;
}

await mkdir(SAIDA, { recursive: true });
await rm(VIDEOS, { recursive: true, force: true });
const browser = await chromium.launch();

try {
  // ---------- Prints estáticos ----------
  const context = await browser.newContext({ viewport, locale: 'pt-BR' });
  const page = await context.newPage();

  await page.goto(`${BASE}/filmes`);
  await page.waitForSelector('app-cartao-filme');
  await print(page, 'filmoteca');

  const cartoes = page.locator('app-cartao-filme');
  const preferido = cartoes.filter({ hasText: 'Pulp Fiction' });
  await ((await preferido.count()) ? preferido.first() : cartoes.first()).click();
  await page.waitForSelector('.avaliacao');
  await print(page, 'detalhes', { fullPage: true });

  await page.goto(`${BASE}/adicionar`);
  await page.getByLabel('Buscar filme no TMDB').fill('senhor dos anéis');
  await page.waitForSelector('.lista .item');
  await print(page, 'adicionar');

  await page.goto(`${BASE}/estatisticas`);
  await page.waitForSelector('.cartoes');
  await print(page, 'estatisticas', { fullPage: true });
  await context.close();

  // ---------- GIF 1: navegação, filtros, detalhes e estatísticas ----------
  await gravarGif('demo-navegacao', async page => {
    await page.goto(`${BASE}/filmes`);
    await page.waitForSelector('app-cartao-filme');
    await esperarImagens(page);
    await pausa(page, 1500);

    await page.getByRole('tab', { name: 'Assistidos' }).click();
    await pausa(page);
    await page.selectOption('select[aria-label="Ordenação"]', 'Nota-Desc');
    await pausa(page, 1500);

    const busca = page.getByLabel('Buscar por título');
    await busca.pressSequentially('pulp', { delay: 150 });
    await pausa(page, 1500);
    if (!(await page.locator('app-cartao-filme').count())) {
      await busca.fill('');
      await pausa(page, 1500);
    }

    await page.locator('app-cartao-filme').first().click();
    await page.waitForSelector('.avaliacao');
    await esperarImagens(page);
    await pausa(page, 1800);
    await page.mouse.wheel(0, 450);
    await pausa(page, 1500);

    await page.getByRole('link', { name: 'Estatísticas' }).click();
    await page.waitForSelector('.cartoes');
    await pausa(page, 1800);
    await page.mouse.wheel(0, 700);
    await pausa(page, 1800);
  });

  // ---------- GIF 2: busca no TMDB e importação ----------
  const idDemonstracao = await gravarGif('demo-adicionar', async page => {
    await page.goto(`${BASE}/adicionar`);
    await pausa(page, 800);
    await page.getByLabel('Buscar filme no TMDB').pressSequentially('toy story', { delay: 130 });
    await page.waitForSelector('.lista .item');
    await esperarImagens(page);
    await pausa(page, 1500);

    const botao = page.locator('.lista .item').first().getByRole('button', { name: 'Quero assistir' });
    if (!(await botao.count())) return null; // já estava na filmoteca: só mostra a busca

    const resposta = page.waitForResponse(r =>
      r.url().includes('/api/tmdb/importar/') && r.request().method() === 'POST');
    await botao.click();
    const r = await resposta;
    const id = r.ok() ? (await r.json()).id : null;
    await pausa(page, 2000);

    await page.getByRole('link', { name: 'Minha filmoteca' }).click();
    await page.waitForSelector('app-cartao-filme');
    await esperarImagens(page);
    await pausa(page, 2000);
    return id;
  });

  // Remove o filme importado só para a demonstração
  if (idDemonstracao) {
    await fetch(`${BASE}/api/filmes/${idDemonstracao}`, { method: 'DELETE' });
    console.log('↺ filme de demonstração removido da filmoteca');
  }
} finally {
  await browser.close();
  await rm(VIDEOS, { recursive: true, force: true });
}
