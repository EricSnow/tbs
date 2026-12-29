const { downloadAndUnzipVSCode, resolveCliArgsFromVSCodeExecutablePath, runTests } = require('@vscode/test-electron');
const cp = require('child_process'), path = require('path');
(async () => {
  const repo = path.resolve(__dirname, '../..'), ext = process.argv[2];
  const exe = await downloadAndUnzipVSCode('stable');
  const [cli, ...args] = resolveCliArgsFromVSCodeExecutablePath(exe);
  console.log(cp.spawnSync(`"${cli}"`, [...args.map(a => `"${a}"`), '--version'], { encoding: 'utf8', shell: true }).stdout);
  const r = cp.spawnSync(`"${cli}"`, [...args.map(a => `"${a}"`), '--install-extension', ext], { encoding: 'utf8', shell: true });
  console.log(r.stdout, r.stderr);
  await runTests({ vscodeExecutablePath: exe, extensionDevelopmentPath: __dirname, extensionTestsPath: path.join(__dirname, 'suite.js'),
    launchArgs: [repo, '--disable-workspace-trust'], extensionTestsEnv: { DEVKIT: ext.includes('csdevkit') ? '1' : '' } });
})().catch(e => { console.error('FAILED', e); process.exit(1); });
