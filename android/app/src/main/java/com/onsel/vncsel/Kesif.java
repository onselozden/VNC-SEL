package com.onsel.vncsel;

import java.io.IOException;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.util.*;

/** Ağdaki VNC-SEL Server'ları UDP 5899 ile bulur */
class Kesif {
    interface Bulundu { void bulundu(String ip, String[] p); }
    static final byte[] SORU = "VSEL?1".getBytes(StandardCharsets.US_ASCII);
    private final DatagramSocket u; private final Bulundu b; private volatile boolean dur; volatile boolean simdi = true; volatile String[] ipler = {}; volatile String ekAglar = "";

    Kesif(Bulundu b) throws SocketException { this.b = b; u = new DatagramSocket(); u.setBroadcast(true); new Thread(this::dinle).start(); new Thread(this::sor).start(); }
    void kapat() { dur = true; u.close(); }
    static String[] coz(DatagramPacket p) {
        if (p.getLength() > 1000) return null; String[] a = new String(p.getData(), 0, p.getLength(), StandardCharsets.UTF_8).split("\\|", -1);
        try { return a.length >= 4 && a[0].equals("VSEL!1") && Integer.parseInt(a[3]) > 0 && Integer.parseInt(a[3]) < 65536 ? a : null; } catch (NumberFormatException e) { return null; }
    }
    private void dinle() { while (!dur) try { DatagramPacket p = new DatagramPacket(new byte[1500], 1500); u.receive(p); String[] a = coz(p); if (a != null) b.bulundu(p.getAddress().getHostAddress(), a); } catch (IOException e) { if (!dur) uyu(100); } }
    static void uyu(int ms) { try { Thread.sleep(ms); } catch (InterruptedException ignored) { } }
    private void yolla(int ip) { if (dur) return; try { u.send(new DatagramPacket(SORU, SORU.length, InetAddress.getByAddress(new byte[]{(byte) (ip >> 24), (byte) (ip >> 16), (byte) (ip >> 8), (byte) ip}), 5899)); } catch (IOException ignored) { } }
    static Integer sayi(String s) { String[] p = s.trim().split("\\."); if (p.length != 4) return null; int r = 0; for (String x : p) try { int v = Integer.parseInt(x); if (v < 0 || v > 255) return null; r = r << 8 | v; } catch (NumberFormatException e) { return null; } return r; }
    static boolean icte(int a) { int b = a >>> 24, c = a >> 16 & 255; return b == 10 || b == 127 || (b == 172 && c >= 16 && c < 32) || (b == 192 && c == 168) || (b == 169 && c == 254); }
    private void tara(int ag, int maske) { long n = ~maske & 0xFFFFFFFFL; if (n > 1023) { maske = 0xFFFFFF00; n = 255; } for (int i = 1; i < n && !dur; i++) { yolla(ag & maske | i); if (i % 32 == 0) uyu(15); } }
    /** 172.20.20.0/24, 172.20.20.0 veya 172.20.20; hatalıysa null */
    static int[] agCoz(String s) {
        int on = 24; String[] p = s.trim().split("/"); try { if (p.length == 2) on = Integer.parseInt(p[1].trim()); } catch (NumberFormatException e) { return null; } if (p.length > 2 || on < 16 || on > 32) return null;
        String a = p[0].trim(); while (a.endsWith(".")) a = a.substring(0, a.length() - 1); while (a.split("\\.").length < 4) a += ".0"; Integer i = sayi(a); if (i == null || !icte(i)) return null; int m = on == 32 ? -1 : ~(-1 >>> on); return new int[]{i & m, m};
    }
    private void sor() {
        for (int tur = 0; !dur; tur++) {
            boolean t = tur % 8 == 0 || simdi; simdi = false; yolla(-1);
            try { for (NetworkInterface n : Collections.list(NetworkInterface.getNetworkInterfaces())) if (n.isUp() && !n.isLoopback()) for (InterfaceAddress a : n.getInterfaceAddresses()) if (a.getAddress() instanceof Inet4Address) { int ip = sayi(a.getAddress().getHostAddress()), on = a.getNetworkPrefixLength(); if (!icte(ip)) continue; int m = on <= 0 || on > 30 ? 0xFFFFFF00 : ~(-1 >>> on); yolla(ip | ~m); if (t) tara(ip, m); } } catch (SocketException | NullPointerException ignored) { }
            for (String s : ipler) { Integer i = sayi(s); if (i != null) yolla(i); }
            if (t) for (String s : ekAglar.split("[,; ]+")) { int[] a = agCoz(s); if (a != null) tara(a[0], a[1]); }
            for (int i = 0; i < 40 && !simdi && !dur; i++) uyu(100);
        }
    }
    /** Adresin şu anki kapısı; cevap yoksa 0 */
    static int portSor(String ip) { try (DatagramSocket c = new DatagramSocket()) { c.setSoTimeout(800); c.send(new DatagramPacket(SORU, SORU.length, InetAddress.getByName(ip), 5899)); DatagramPacket p = new DatagramPacket(new byte[1500], 1500); c.receive(p); String[] a = coz(p); if (a != null) return Integer.parseInt(a[3]); } catch (IOException ignored) { } return 0; }
}
