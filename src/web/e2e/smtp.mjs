// 只在本机的假邮件服务器：收下信，不转发。浏览器测试用它；也可以单独运行，看 API 发了什么：
//   node src/web/e2e/smtp.mjs
// API 要这样配置：Email__Host=127.0.0.1、Email__Port=2525、Email__EnableSsl=false、Email__From=staging@example.com
import { createServer } from 'node:net';
import { resolve } from 'node:path';

export const PORT = 2525;

/** 起服务器。mails 是收到的信 { to, body }；用完要 close() */
export async function startSmtp(onMail = () => {}) {
  const mails = [];
  const sockets = new Set();
  const server = createServer((socket) => {
    sockets.add(socket);
    socket.on('close', () => sockets.delete(socket));
    socket.on('error', () => {});
    let rest = '';
    let to = '';
    let data = null;                                                     // 正在收正文时是一个数组
    const say = (text) => socket.write(`${text}\r\n`);
    say('220 fake');
    socket.setEncoding('latin1');
    socket.on('data', (chunk) => {
      const lines = (rest + chunk).split('\r\n');
      rest = lines.pop();
      for (const line of lines) {
        if (data) {
          if (line !== '.') { data.push(line.startsWith('.') ? line.slice(1) : line); continue; }
          const mail = { to, body: decode(data) };
          data = null;
          mails.push(mail);
          onMail(mail);
          say('250 taken');
        } else if (/^RCPT/i.test(line)) {
          to = line.replace(/^.*<(.*)>.*$/, '$1');
          say('250 ok');
        } else if (/^DATA/i.test(line)) {
          data = [];
          say('354 go on');
        } else if (/^QUIT/i.test(line)) {
          say('221 bye');
          socket.end();
        } else say('250 ok');                                            // EHLO、MAIL、RSET：不提供 AUTH 和 TLS
      }
    });
  });
  await new Promise((done, failed) => server.once('error', failed).listen(PORT, '127.0.0.1', done));
  return {
    mails,
    close: () => new Promise((done) => { server.close(done); for (const socket of sockets) socket.destroy(); }),
  };
}

function decode(lines) {
  const blank = lines.indexOf('');
  const head = lines.slice(0, blank).join('\n');
  const body = lines.slice(blank + 1);
  if (/^Content-Transfer-Encoding:\s*base64/im.test(head)) return Buffer.from(body.join(''), 'base64').toString('utf8');
  let text = body.join('\n');
  if (/^Content-Transfer-Encoding:\s*quoted-printable/im.test(head)) {
    text = text.replace(/=\n/g, '').replace(/=([0-9A-F]{2})/gi, (_, hex) => String.fromCharCode(parseInt(hex, 16)));
  }
  return Buffer.from(text, 'latin1').toString('utf8');
}

if (process.argv[1] && resolve(process.argv[1]) === import.meta.filename) {
  await startSmtp((mail) => console.log(`\n收到一封信，给 ${mail.to}：\n${mail.body.replace(/<br \/>/g, '\n').replace(/<[^>]+>/g, '')}`));
  console.log(`假邮件服务器开着，端口 ${PORT}。信只显示在这里，不会寄出去。Ctrl+C 停掉`);
}
