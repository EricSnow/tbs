const { downloadAndUnzipVSCode, resolveCliArgsFromVSCodeExecutablePath, runTests } = require('@vscode/test-electron');
const cp = require('child_process'), path = require('path');
(async () => {
  const repo = path.resolve(__dirname, '../..'), ext = process.argv[2];
  const exe = await downloadAndUnzipVSCode('stable');
  const [cli, ...args] = resolveCliArgsFromVSCodeExecutablePath(exe);
  console.log(cp.spawnSync(`"${cli}"`, [...args.map(a => `"${a}"`), '--version'], { encoding: 'utf8', shell: true }).stdout);
  const r = cp.spawnSync(`"${cli}"`, [...args.map(a => `"${a}"`), '--install-extension', ext], { encoding: 'utf8', shell: true });
  console.log(r.stdout, r.stderr);
  if (process.env.PROTOCOL) {
    const fs = require('fs');
    fs.writeFileSync(path.join(repo, 'Tests', 'TmpProof.cs'), 'using Microsoft.VisualStudio.TestTools.UnitTesting;\nnamespace TBS.Tests\n{\n\t[TestClass]\n\tpublic class TmpProof\n\t{\n\t\t[TestMethod]\n\t\tpublic void Ran() => System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tmpproof.txt"), System.Environment.CommandLine);\n\t}\n}\n');
    if (process.env.PROTOCOL === 'default') fs.unlinkSync(path.join(repo, '.vscode', 'settings.json'));
  }
  await runTests({ vscodeExecutablePath: exe, extensionDevelopmentPath: __dirname, extensionTestsPath: path.join(__dirname, 'suite.js'),
    launchArgs: [repo, '--disable-workspace-trust'], extensionTestsEnv: { PROTOCOL: process.env.PROTOCOL || '', DEVKIT: ext.includes('csdevkit') ? '1' : '' } });
})().catch(e => { console.error('FAILED', e); process.exit(1); });
