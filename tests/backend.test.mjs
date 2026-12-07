import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs/promises';
import path from 'node:path';
import os from 'node:os';
import crypto from 'node:crypto';
import zlib from 'node:zlib';
import { run } from '../src/backend.mjs';

function png(alpha=true) {
  function crc(bytes) { let c=0xffffffff; for(const b of bytes){c^=b;for(let i=0;i<8;i++)c=(c>>>1)^((c&1)?0xedb88320:0);}return(c^0xffffffff)>>>0; }
  function chunk(name,bytes) {const type=Buffer.from(name),n=Buffer.alloc(4),c=Buffer.alloc(4);n.writeUInt32BE(bytes.length);c.writeUInt32BE(crc(Buffer.concat([type,bytes])));return Buffer.concat([n,type,bytes,c]);}
  const header=Buffer.alloc(13);header.writeUInt32BE(8,0);header.writeUInt32BE(8,4);header[8]=8;header[9]=alpha?6:2;
  return Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',header),chunk('IDAT',zlib.deflateSync(Buffer.alloc((8*(alpha?4:3)+1)*8))),chunk('IEND',Buffer.alloc(0))]);
}
async function harness(t, behavior={}) {
  const root=await fs.mkdtemp(path.join(os.tmpdir(),'QQTransparentAvatar-test-'));
  t.after(async()=>{
    const resolved=path.resolve(root);
    if(path.dirname(resolved)!==path.resolve(os.tmpdir())||!path.basename(resolved).startsWith('QQTransparentAvatar-test-'))throw new Error('Unsafe cleanup target');
    await fs.rm(resolved,{recursive:true,force:true});
  });
  const image=path.join(root,'input.png'),config=path.join(root,'webui.json'),out=path.join(root,'results');
  const bytes=png(behavior.opaque!==true),secret=crypto.randomBytes(16).toString('hex');
  await fs.writeFile(image,bytes);await fs.writeFile(config,JSON.stringify({port:6099,token:secret}));
  const stats={uploadCalls:0,loginReads:0,logoutCalls:0,events:[],fileSnapshotMatched:false,requests:0};
  const respond=data=>new Response(JSON.stringify({code:0,data}),{headers:{'content-type':'application/json'}});
  const fakeFetch=async(input,init={})=>{
    stats.requests++;
    const url=new URL(input);
    if(url.hostname==='q1.qlogo.cn')return new Response(png());
    assert.equal(url.origin,'http://127.0.0.1:6099');
    const body=JSON.parse(init.body||'{}');
    if(url.pathname==='/api/auth/login'){
      assert.equal(body.hash,crypto.createHash('sha256').update(secret+'.napcat').digest('hex'));
      return respond({Credential:'ephemeral-test-session'});
    }
    assert.equal(init.headers.Authorization,'Bearer ephemeral-test-session');
    if(url.pathname==='/api/auth/logout'){stats.logoutCalls++;return respond(null);}
    assert.equal(url.pathname,'/api/Debug/call');
    if(body.action==='get_login_info'){
      stats.loginReads++;
      const uin=behavior.wrongAccount||behavior.switchAccount&&stats.loginReads>1?'987654321':'123456789';
      return respond({user_id:uin,nickname:'test'});
    }
    if(body.action==='get_status')return respond({online:!behavior.offline});
    assert.equal(body.action,'set_qq_avatar','Only the avatar mutation is permitted');
    stats.uploadCalls++;
    stats.fileSnapshotMatched=(await fs.readFile(body.params.file)).equals(bytes);
    if(behavior.lostResponse){const e=new Error('network reset');e.cause={code:'ECONNRESET'};throw e;}
    if(behavior.apiFailure)return new Response(JSON.stringify({code:-1,message:'test rejection'}));
    return respond(null);
  };
  const invoke=operation=>run({operation,uin:'123456789',image,config,out},{fetch:fakeFetch,emit:e=>stats.events.push(e)});
  return {root,stats,invoke,secret};
}

test('connect checks account without changing the avatar',async t=>{
  const h=await harness(t);const r=await h.invoke('connect');
  assert.equal(r.account.matches,true);assert.equal(r.account.online,true);assert.equal(h.stats.uploadCalls,0);assert.equal(h.stats.logoutCalls,1);
});
test('a different logged-in account is blocked before upload',async t=>{
  const h=await harness(t,{wrongAccount:true});await assert.rejects(h.invoke('upload'),/不一致/);assert.equal(h.stats.uploadCalls,0);
});
test('account changes while backing up are blocked',async t=>{
  const h=await harness(t,{switchAccount:true});await assert.rejects(h.invoke('upload'),/发生了变化/);assert.equal(h.stats.uploadCalls,0);
});
test('offline accounts and opaque PNGs cannot upload',async t=>{
  const h=await harness(t,{offline:true});await assert.rejects(h.invoke('upload'),/未在线/);assert.equal(h.stats.uploadCalls,0);
  const opaque=await harness(t,{opaque:true});await assert.rejects(opaque.invoke('upload'),/透明通道/);assert.equal(opaque.stats.requests,0);
});
test('upload uses original PNG bytes exactly once and saves backups',async t=>{
  const h=await harness(t);const r=await h.invoke('upload');
  assert.equal(r.uploadAccepted,true);assert.equal(h.stats.uploadCalls,1);assert.equal(h.stats.fileSnapshotMatched,true);assert.equal(h.stats.logoutCalls,1);
  assert.ok((await fs.stat(r.before['640'].file)).size>0);assert.ok((await fs.stat(r.after['640'].file)).size>0);
  const saved=await fs.readFile(r.resultFile,'utf8');assert.ok(!saved.includes(h.secret));assert.ok(!JSON.stringify(h.stats.events).includes(h.secret));
  assert.ok(!(await fs.readdir(path.dirname(r.resultFile))).some(x=>x.endsWith('-upload.png')));
});
test('a lost response is marked uncertain and never retried',async t=>{
  const h=await harness(t,{lostResponse:true});await assert.rejects(h.invoke('upload'),e=>e.uncertain===true);assert.equal(h.stats.uploadCalls,1);
});
test('a definitive API rejection is not reported as a timeout',async t=>{
  const h=await harness(t,{apiFailure:true});await assert.rejects(h.invoke('upload'),e=>e.definitive===true&&!e.uncertain);assert.equal(h.stats.uploadCalls,1);
});
