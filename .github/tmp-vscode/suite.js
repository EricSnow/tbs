const vscode = require('vscode'), fs = require('fs'), path = require('path');
const say = (...a) => console.log('CHECK', ...a), sleep = ms => new Promise(r => setTimeout(r, ms));
exports.activate = () => {};
exports.run = async () => {
  const folder = vscode.workspace.workspaceFolders[0], root = folder.uri.fsPath;
  for (const id of ['ms-dotnettools.csharp', 'ms-dotnettools.csdevkit']) { const e = vscode.extensions.getExtension(id); say(id, e ? e.packageJSON.version : 'not installed'); }
  const kit = vscode.extensions.getExtension('ms-dotnettools.csdevkit');
  if (kit) {
    const conf = [].concat(kit.packageJSON.contributes.configuration);
    for (const c of conf) { const p = (c.properties || {})['dotnet.testWindow.useTestingPlatformProtocol']; if (p) say('setting', JSON.stringify(p)); }
    say('value', JSON.stringify(vscode.workspace.getConfiguration().inspect('dotnet.testWindow.useTestingPlatformProtocol')));
  }
  if (process.env.PROTOCOL) {
    const proof = path.join(require('os').tmpdir(), 'tmpproof.txt');
    await kit.activate(); await sleep(60000);
    for (const c of ['testing.refreshTests', 'testing.runAll']) {
      const t0 = Date.now();
      const r = await Promise.race([vscode.commands.executeCommand(c).then(() => 'done', e => 'error ' + e), sleep(240000).then(() => 'still going')]);
      say(c, r, Math.round((Date.now() - t0) / 1000) + 's');
    }
    for (let i = 0; i < 60 && !fs.existsSync(proof); ++i) await sleep(2000);
    say('Testing view ran the tests:', fs.existsSync(proof) ? 'YES ' + fs.readFileSync(proof, 'utf8').slice(0, 300) : 'NO');
    return;
  }
  await vscode.extensions.getExtension('ms-dotnettools.csharp').activate();
  say('tasks', (await vscode.tasks.fetchTasks()).filter(t => t.source === 'Workspace').map(t => t.name).join(' | '));
  const file = path.join(root, 'UI', 'Program.cs'), line = fs.readFileSync(file, 'utf8').split('\n').findIndex(l => l.includes('LoggingConfigFile.Prepare'));
  vscode.debug.addBreakpoints([new vscode.SourceBreakpoint(new vscode.Location(vscode.Uri.file(file), new vscode.Position(line, 0)))]);
  let stopped = null, ended = false, session = null; const out = [];
  vscode.debug.registerDebugAdapterTrackerFactory('*', { createDebugAdapterTracker: s => ({ onDidSendMessage: m => {
    if (m.type !== 'event') return;
    if (m.event === 'stopped') { stopped = m.body; session = s; }
    if (m.event === 'exited' || m.event === 'terminated') { ended = true; out.push(m.event + JSON.stringify(m.body || {})); }
    if (m.event === 'output' && m.body.category !== 'telemetry' && !/Loaded '/.test(m.body.output)) out.push(m.body.output.trim()); } }) });
  vscode.tasks.onDidEndTaskProcess(e => say('task ended', e.execution.task.name, 'exit', e.exitCode));
  const t = Date.now(); say('F5 started', await vscode.debug.startDebugging(folder, 'Play TBS'), Math.round((Date.now() - t) / 1000) + 's');
  for (let i = 0; i < 120 && !stopped && !ended; ++i) await sleep(500);
  if (!stopped) { say('output', out.slice(-15).join('\n')); throw new Error('breakpoint not hit'); }
  const st = await session.customRequest('stackTrace', { threadId: stopped.threadId }); say('stopped', stopped.reason, st.stackFrames[0].name, st.stackFrames[0].line);
  await session.customRequest('continue', { threadId: stopped.threadId }); await sleep(20000);
  say('still running after 20s', !ended); say('output', out.slice(-10).join('\n'));
  await vscode.debug.stopDebugging();
};
