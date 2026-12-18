//! Private stdio transport for the Windows game. No local server, RPC socket,
//! file access, address publication or direct transport. Only the invited
//! endpoint and a single game-specific bidirectional stream are supported.
use iroh::{
    Endpoint, EndpointAddr, RelayMode, RelayUrl, SecretKey,
    defaults::prod,
    endpoint::{Connection, RecvStream, SendStream, presets},
};
use miniz_oxide::{deflate::compress_to_vec, inflate::decompress_to_vec_with_limit};
use std::{
    collections::HashMap,
    io::{self, BufRead, Read, Write},
    time::{Duration, Instant},
};
use tokio::{sync::mpsc, task::JoinSet, time::timeout};

const ALPN: &[u8] = b"sillyeok/friends/1";
const MAX_REQUEST: usize = 1024;
const MAX_REPORT: usize = 32768;
const MAX_PEERS: usize = 8; // allow a reconnect before its old session times out
const GRACE: Duration = Duration::from_millis(900);
type Queue = mpsc::Receiver<String>;

fn line(input: &mut impl BufRead) -> Option<String> {
    let mut s = String::new();
    input
        .take((MAX_REPORT + 24) as u64)
        .read_line(&mut s)
        .ok()?;
    Some(s.strip_suffix('\n')?.trim_end_matches('\r').to_owned())
}

fn output(value: &str) -> io::Result<()> {
    let mut out = io::stdout().lock();
    writeln!(out, "{value}")?;
    out.flush()
}

// Never put the invitation or the secret on the command line or in a log.
// Only the host binds the derived identity. Guests use fresh random identities.
fn opening(s: &str) -> Option<(bool, usize, SecretKey)> {
    let (mode, hex) = s.split_once(' ')?;
    let (host, route) = match mode {
        "host" => (true, 0),
        "guest0" => (false, 0),
        "guest1" => (false, 1),
        "guest2" => (false, 2),
        "guest3" => (false, 3),
        _ => return None,
    };
    if hex.len() != 64 || !hex.is_ascii() {
        return None;
    }
    let mut key = [0u8; 32];
    for (i, v) in key.iter_mut().enumerate() {
        *v = u8::from_str_radix(&hex[2 * i..2 * i + 2], 16).ok()?;
    }
    Some((host, route, SecretKey::from_bytes(&key)))
}

fn unpack(bytes: &[u8], limit: usize) -> Option<String> {
    let json = decompress_to_vec_with_limit(bytes, limit).ok()?;
    if json.first() != Some(&b'{')
        || json.last() != Some(&b'}')
        || json.iter().any(|b| b.is_ascii_control())
    {
        return None;
    }
    String::from_utf8(json).ok()
}

async fn read_one(recv: &mut RecvStream, limit: usize) -> Option<String> {
    let mut size = [0; 2];
    recv.read_exact(&mut size).await.ok()?;
    let n = u16::from_be_bytes(size) as usize;
    if n == 0 || n > limit + 64 {
        return None;
    }
    let mut body = vec![0; n];
    recv.read_exact(&mut body).await.ok()?;
    unpack(&body, limit)
}

async fn receive(mut recv: RecvStream, id: u32, host: bool) {
    let limit = if host { MAX_REQUEST } else { MAX_REPORT };
    let mut since = Instant::now();
    let mut count = 0;
    let mut wait = Duration::from_secs(7);
    while let Ok(Some(json)) = timeout(wait, read_one(&mut recv, limit)).await {
        if since.elapsed() >= Duration::from_secs(1) {
            since = Instant::now();
            count = 0;
        }
        count += 1;
        if count > 80 || output(&format!("{id} {json}")).is_err() {
            return;
        }
        wait = Duration::from_secs(12);
    }
}

async fn transmit(mut send: SendStream, mut commands: Queue) {
    while let Some(request) = commands.recv().await {
        let data = compress_to_vec(request.as_bytes(), 2);
        let mut packet = Vec::with_capacity(data.len() + 2);
        packet.extend_from_slice(&(data.len() as u16).to_be_bytes());
        packet.extend_from_slice(&data);
        if !matches!(
            timeout(Duration::from_secs(4), send.write_all(&packet)).await,
            Ok(Ok(()))
        ) {
            return;
        }
    }
    if send.finish().is_ok() {
        let _ = timeout(GRACE, send.stopped()).await;
    }
}

async fn play(conn: Connection, id: u32, outgoing: Queue, host: bool) {
    let streams = async {
        if host {
            conn.accept_bi().await
        } else {
            conn.open_bi().await
        }
    };
    if let Ok(Ok((send, recv))) = timeout(Duration::from_secs(7), streams).await {
        // Never cancel a partial read in order to send a different frame.
        tokio::select! {
            _ = receive(recv, id, host) => (),
            _ = transmit(send, outgoing) => (),
        }
    }
}

async fn watch_relay(ep: &Endpoint) {
    loop {
        tokio::time::sleep(Duration::from_secs(1)).await;
        if timeout(Duration::from_secs(10), ep.online()).await.is_err() {
            return;
        }
    }
}

// Route indices on invitations are stable across game updates. Prefer AP for
// a Korean lobby. If it cannot be reached, the host picks a reachable backup
// before showing the code. The guest never needs to select a region.
fn relays() -> [RelayUrl; 4] {
    [
        prod::default_ap_relay().url,
        prod::default_na_west_relay().url,
        prod::default_na_east_relay().url,
        prod::default_eu_relay().url,
    ]
}

async fn connect_relay(host: bool, route: usize, key: &SecretKey) -> Option<(Endpoint, usize)> {
    let urls = relays();
    let attempts = if host { 2 } else { 1 };
    for attempt in 0..attempts {
        let choices = if attempt == 0 {
            &urls[route..=route]
        } else {
            &urls[1..]
        };
        let mut builder = Endpoint::builder(presets::N0)
            .clear_ip_transports()
            .clear_address_lookup()
            .relay_mode(RelayMode::custom(choices.iter().cloned()));
        if host {
            builder = builder.secret_key(key.clone()).alpns(vec![ALPN.to_vec()]);
        }
        let ep = builder.bind().await.ok()?;
        let wait = if host { 6 } else { 9 };
        if timeout(Duration::from_secs(wait), ep.online())
            .await
            .is_ok()
        {
            let address = ep.addr();
            if let Some(region) = urls
                .iter()
                .position(|u| address.relay_urls().any(|a| a == u))
            {
                return Some((ep, region));
            }
        }
        let _ = timeout(GRACE, ep.close()).await;
    }
    None
}

async fn run(ep: &Endpoint, host: bool, route: usize, key: SecretKey, mut input: Queue) {
    let mut peers: HashMap<u32, mpsc::Sender<String>> = HashMap::new();
    let mut workers = JoinSet::new();
    let mut serial = 1;
    if !host {
        let address = EndpointAddr::new(key.public()).with_relay_url(relays()[route].clone());
        let Ok(Ok(conn)) = timeout(Duration::from_secs(8), ep.connect(address, ALPN)).await else {
            let _ = output("NO_ROOM");
            return;
        };
        let (tx, rx) = mpsc::channel(12);
        peers.insert(1, tx);
        workers.spawn(async move {
            play(conn, 1, rx, false).await;
            1
        });
    }
    if output(&format!("READY {route}")).is_err() {
        return;
    }
    let watchdog = watch_relay(ep);
    tokio::pin!(watchdog);
    loop {
        tokio::select! {
            _ = &mut watchdog => { let _ = output("OFFLINE"); break; }
            cmd = input.recv() => {
                let Some(cmd) = cmd else { break; };
                let Some((dest, body)) = cmd.split_once(' ') else { break; };
                let Ok(id) = dest.parse::<u32>() else { break; };
                if let Some(sender) = peers.get(&id) {
                    if body == "-" || sender.try_send(body.to_owned()).is_err() {
                        peers.remove(&id);
                    }
                }
            }
            incoming = ep.accept(), if host => {
                let Some(request) = incoming else { break; };
                if workers.len() >= MAX_PEERS { request.refuse(); continue; }
                serial += 1;
                let id = serial;
                let (tx,rx) = mpsc::channel(12);
                peers.insert(id, tx);
                workers.spawn(async move {
                    if let Ok(Ok(conn)) = timeout(Duration::from_secs(6), async { request.await }).await {
                        play(conn, id, rx, true).await;
                    }
                    id
                });
            }
            Some(result) = workers.join_next(), if !workers.is_empty() => {
                let Ok(id) = result else { break; };
                peers.remove(&id);
                if output(&format!("{id} -")).is_err() || !host { break; }
            }
        }
    }
    drop(peers);
    let _ = timeout(GRACE, async {
        while workers.join_next().await.is_some() {}
    })
    .await;
}

#[tokio::main(worker_threads = 2)]
async fn main() {
    let Some((host, route, key)) = line(&mut io::stdin().lock()).and_then(|s| opening(&s)) else {
        return;
    };
    let (tx, mut rx) = mpsc::channel(64);
    // Blocking stdin must not prevent the Tokio runtime from shutting down.
    std::thread::spawn(move || {
        let mut stdin = io::stdin().lock();
        while let Some(cmd) = line(&mut stdin) {
            if tx.blocking_send(cmd).is_err() {
                break;
            }
        }
    });
    let bound = tokio::select! {
        _ = rx.recv() => return,
        choice = connect_relay(host, route, &key) => choice,
    };
    let Some((ep, selected)) = bound else {
        let _ = output("OFFLINE");
        return;
    };
    run(&ep, host, selected, key, rx).await;
    let _ = timeout(GRACE, ep.close()).await;
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn bounded_frames_cannot_inject_commands() {
        let ok = br#"{"Op":"ready","Value":1}"#;
        assert_eq!(
            unpack(&compress_to_vec(ok, 2), MAX_REQUEST)
                .unwrap()
                .as_bytes(),
            ok
        );
        for bytes in [
            &b"{}\n1 {}"[..],
            &b"{}\r2 {}"[..],
            &b"wrong"[..],
            &b"{\xff}"[..],
        ] {
            assert!(unpack(&compress_to_vec(bytes, 2), MAX_REQUEST).is_none());
        }
        let big = format!("{{{}}}", "0".repeat(MAX_REQUEST));
        assert!(unpack(&compress_to_vec(big.as_bytes(), 2), MAX_REQUEST).is_none());
        assert!(unpack(&[1, 2, 3], MAX_REPORT).is_none());
    }

    #[test]
    fn only_fixed_game_modes_and_regions_are_allowed() {
        let key = "ab".repeat(32);
        for mode in ["host", "guest0", "guest1", "guest2", "guest3"] {
            assert!(opening(&format!("{mode} {key}")).is_some());
        }
        for mode in ["host0", "guest4", "https://localhost", ""] {
            assert!(opening(&format!("{mode} {key}")).is_none());
        }
        assert!(opening("host 0000").is_none());
        assert!(opening(&format!("host {}", "가".repeat(21) + "1")).is_none());
    }
}
