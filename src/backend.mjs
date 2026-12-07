import fs from 'node:fs/promises';
import path from 'node:path';
import crypto from 'node:crypto';
import { pathToFileURL } from 'node:url';

export function inspectPng(bytes) {
  const signature = Buffer.from([137,80,78,71,13,10,26,10]);
  if (bytes.length < 33 || !bytes.subarray(0,8).equals(signature) || bytes.toString('ascii',12,16) !== 'IHDR')
    throw new Error('请选择有效的 PNG 图片。');
  const width = bytes.readUInt32BE(16), height = bytes.readUInt32BE(20);
  if (width < 1 || width > 4096 || width !== height) throw new Error('图片须为正方形，边长不超过 4096 像素。');
  let alpha = [4,6].includes(bytes[25]), data = false, end = false, i = 8;
  while (i <= bytes.length - 12) {
    const n = bytes.readUInt32BE(i);
    if (n > bytes.length - i - 12) throw new Error('PNG 图片数据不完整。');
    const type = bytes.toString('ascii',i+4,i+8);
    if (type === 'tRNS') alpha = true;
    if (type === 'IDAT') data = true;
    i += n + 12;
    if (type === 'IEND') { end = true; break; }
  }
  if (!data || !end || i !== bytes.length) throw new Error('PNG 图片数据块无效。');
  if (!alpha) throw new Error('这张 PNG 没有透明通道。');
  return { width, height };
}

export async function run(options, dependencies = {}) {
  const fetcher = dependencies.fetch || globalThis.fetch;
  const emit = dependencies.emit || (() => {});
  const log = message => emit({ type:'log', message });
  if (!/^\d{5,12}$/.test(options.uin || '')) throw new Error('请填写完整的 QQ 号。');
  if (!['connect','upload'].includes(options.operation)) throw new Error('未知操作。');
  let bytes, image;
  if (options.operation === 'upload') {
    image = path.resolve(options.image || '');
    const stat = await fs.stat(image);
    if (!stat.isFile() || stat.size > 20*1024*1024) throw new Error('请选择不超过 20 MB 的 PNG 图片。');
    bytes = await fs.readFile(image);
    inspectPng(bytes);
  }
  let config;
  try { config = JSON.parse(await fs.readFile(options.config,'utf8')); }
  catch { throw new Error('没有找到 NapCat 管理配置。请在“设置”中选择安装目录或 webui.json。'); }
  const port = Number(config.port || 6099);
  if (!Number.isInteger(port) || port < 1 || port > 65535 || typeof config.token !== 'string' || !config.token)
    throw new Error('NapCat 管理配置缺少有效端口或 Token。');
  const base = 'http://127.0.0.1:' + port;
  let credential, uploadStarted = false, uploadAccepted = false, result, resultFile, uploadFile;
  async function post(route, body = {}, timeout = 10000) {
    let response;
    try {
      response = await fetcher(base+route, {
        method:'POST', redirect:'error', signal:AbortSignal.timeout(timeout),
        headers:{ 'Content-Type':'application/json', ...(credential ? { Authorization:'Bearer '+credential } : {}) },
        body:JSON.stringify(body)
      });
    } catch (error) {
      const refused = error.cause?.code === 'ECONNREFUSED' || error.cause?.errors?.some(e => e.code === 'ECONNREFUSED');
      if (refused) throw new Error('NapCat 尚未运行。请点击“启动 NapCat”，并登录相同的 QQ 号。');
      throw new Error(error.name === 'TimeoutError' ? '连接 NapCat 超时，请检查它是否正常运行。' : '无法连接本机 NapCat 管理接口。');
    }
    if (!response.ok) throw new Error('NapCat 管理接口返回 HTTP '+response.status+'。');
    const value = await response.json();
    if (value.code !== 0) {
      const error = new Error('NapCat：'+(value.message || value.msg || '操作未成功'));
      error.definitive = true;
      throw error;
    }
    return value.data;
  }
  async function call(action, params = {}, timeout = 10000) {
    const value = await post('/api/Debug/call',{ action, params },timeout);
    if (value && typeof value === 'object' && 'retcode' in value) {
      if (value.retcode !== 0 || value.status === 'failed') {
        const error = new Error('NapCat：'+(value.message || value.wording || '操作未成功'));
        error.definitive = true;
        throw error;
      }
      return value.data;
    }
    return value;
  }
  const out = path.resolve(options.out || 'results');
  async function downloadAvatar(size, prefix) {
    const url = new URL('https://q1.qlogo.cn/g');
    url.search = new URLSearchParams({b:'qq',nk:options.uin,s:String(size),t:String(Date.now())}).toString();
    const response = await fetcher(url, { redirect:'error', signal:AbortSignal.timeout(8000) });
    if (!response.ok) throw new Error('头像下载 HTTP '+response.status);
    const body = Buffer.from(await response.arrayBuffer());
    if (body.length > 10*1024*1024) throw new Error('返回的头像文件过大');
    const png = body.subarray(0,8).equals(Buffer.from([137,80,78,71,13,10,26,10]));
    const jpg = body[0] === 0xff && body[1] === 0xd8;
    if (!png && !jpg) throw new Error('返回的头像图片格式无法识别');
    const file = path.join(out,prefix+'-'+size+(png?'.png':'.jpg'));
    await fs.writeFile(file,body,{flag:'wx'});
    return { file, format:png?'png':'jpg', sha256:crypto.createHash('sha256').update(body).digest('hex') };
  }
  try {
    log('正在连接本机 NapCat…');
    const auth = await post('/api/auth/login',{hash:crypto.createHash('sha256').update(config.token+'.napcat').digest('hex')});
    if (auth?.require2FA) throw new Error('NapCat 开启了管理端两步验证，此版本暂不支持。');
    if (!auth?.Credential) throw new Error('NapCat 没有返回管理会话。');
    credential = auth.Credential;
    const login = await call('get_login_info');
    const status = await call('get_status');
    const uin = String(login?.user_id ?? login?.uin ?? '');
    const account = { uin, nickname:login?.nickname || '', online:status?.online === true, matches:uin===options.uin };
    if (options.operation === 'connect') return { account };
    if (!account.matches) throw new Error(`当前登录的是 ${uin || '未知账号'}，与填写的 ${options.uin} 不一致。请先切换账号。`);
    if (!account.online) throw new Error('目标 QQ 当前未在线，请先在 NapCat 完成登录。');
    await fs.mkdir(out,{recursive:true});
    const stamp = new Date().toISOString().replaceAll(':','-').replaceAll('.','-')+'-'+crypto.randomBytes(3).toString('hex');
    result = { time:new Date().toISOString(), account, image, uploadAccepted:false, before:{}, after:{} };
    resultFile = path.join(out,stamp+'-result.json');
    log('正在备份当前头像…');
    for (const size of [640,100]) {
      try { result.before[size] = await downloadAvatar(size,stamp+'-before'); }
      catch { result.before[size] = { error:'旧头像备份未完成' }; }
    }
    // Recheck after the backup: the account could have changed while the request was pending.
    const latest = await call('get_login_info');
    const latestStatus = await call('get_status');
    if (String(latest?.user_id ?? latest?.uin ?? '') !== options.uin || latestStatus?.online !== true)
      throw new Error('登录账号或在线状态发生了变化，已停止上传。');
    log('正在上传 PNG 原文件，请稍候…');
    uploadFile = path.join(out,stamp+'-upload.png');
    await fs.writeFile(uploadFile,bytes,{flag:'wx'});
    uploadStarted = true;
    await call('set_qq_avatar',{ file:uploadFile },35000);
    uploadAccepted = result.uploadAccepted = true;
    await fs.writeFile(resultFile,JSON.stringify(result,null,2),{flag:'wx'});
    log('上传已被接受，正在检查 QQ 返回的头像…');
    for (const size of [100,640]) {
      try {
        result.after[size] = await downloadAvatar(size,stamp+'-after');
        result.after[size].changed = result.before[size]?.sha256 ? result.after[size].sha256 !== result.before[size].sha256 : null;
      } catch { result.after[size] = { error:'新头像暂时无法下载，可能正在更新缓存' }; }
    }
    await fs.writeFile(resultFile,JSON.stringify(result,null,2));
    return { ...result, resultFile };
  } catch (error) {
    if (uploadAccepted) return { ...result, resultFile, uploadAccepted:true, verificationError:'头像已上传，但检查结果未能完整保存。' };
    if (uploadStarted && !error.definitive) error.uncertain = true;
    throw error;
  } finally {
    if (uploadFile && uploadAccepted) { try { await fs.unlink(uploadFile); } catch {} }
    if (credential) { try { await post('/api/auth/logout',{},5000); } catch {} credential = undefined; }
  }
}

if (process.argv[1] && pathToFileURL(path.resolve(process.argv[1])).href === import.meta.url) {
  const emit = value => process.stdout.write(JSON.stringify(value)+'\n');
  try {
    const options = {};
    const keys = { '--operation':'operation', '--image':'image', '--config':'config', '--expected-uin':'uin', '--out':'out' };
    for (let i=2;i<process.argv.length;i++) {
      const key = keys[process.argv[i]];
      if (!key || !process.argv[i+1]) throw new Error('启动参数无效。');
      options[key] = process.argv[++i];
    }
    const value = await run(options,{emit});
    emit({type:'result',value});
  } catch (error) {
    emit({type:'error',message:error.message,uncertain:error.uncertain===true});
    process.exitCode=1;
  }
}
