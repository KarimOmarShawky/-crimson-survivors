window.crimson = (function () {
    let canvas = null, ctx = null;
    let dotnetRef = null;
    let lastTs = 0;
    let running = false;
    const keys = {};
    let joy = { active: false, id: -1, ox: 0, oy: 0, dx: 0, dy: 0 };

    function resize() {
        if (!canvas) return;
        canvas.width = window.innerWidth;
        canvas.height = window.innerHeight;
    }

    function inputVector() {
        let x = 0, y = 0;
        if (keys['a'] || keys['arrowleft']) x -= 1;
        if (keys['d'] || keys['arrowright']) x += 1;
        if (keys['w'] || keys['arrowup']) y -= 1;
        if (keys['s'] || keys['arrowdown']) y += 1;
        if (x === 0 && y === 0 && joy.active) { x = joy.dx; y = joy.dy; }
        return [x, y];
    }

    function frame(ts) {
        if (!running) return;
        const dt = lastTs ? Math.min((ts - lastTs) / 1000, 0.05) : 0.016;
        lastTs = ts;
        const v = inputVector();
        dotnetRef.invokeMethodAsync('OnFrame', dt, v[0], v[1], canvas.width, canvas.height)
            .catch(function () { /* component disposed */ });
        requestAnimationFrame(frame);
    }

    function start(ref) {
        dotnetRef = ref;
        canvas = document.getElementById('gameCanvas');
        ctx = canvas.getContext('2d');
        resize();
        window.addEventListener('resize', resize);
        window.addEventListener('keydown', function (e) {
            keys[e.key.toLowerCase()] = true;
            if (['arrowup', 'arrowdown', 'arrowleft', 'arrowright', ' '].includes(e.key.toLowerCase())) e.preventDefault();
        });
        window.addEventListener('keyup', function (e) { keys[e.key.toLowerCase()] = false; });

        canvas.addEventListener('touchstart', function (e) {
            const t = e.changedTouches[0];
            joy.active = true; joy.id = t.identifier; joy.ox = t.clientX; joy.oy = t.clientY; joy.dx = 0; joy.dy = 0;
            e.preventDefault();
        }, { passive: false });
        canvas.addEventListener('touchmove', function (e) {
            for (const t of e.changedTouches) {
                if (t.identifier === joy.id) {
                    let dx = (t.clientX - joy.ox) / 50, dy = (t.clientY - joy.oy) / 50;
                    const m = Math.hypot(dx, dy);
                    if (m > 1) { dx /= m; dy /= m; }
                    joy.dx = dx; joy.dy = dy;
                }
            }
            e.preventDefault();
        }, { passive: false });
        const endTouch = function (e) {
            for (const t of e.changedTouches) if (t.identifier === joy.id) { joy.active = false; joy.dx = 0; joy.dy = 0; }
        };
        canvas.addEventListener('touchend', endTouch);
        canvas.addEventListener('touchcancel', endTouch);

        running = true;
        lastTs = 0;
        requestAnimationFrame(frame);
    }

    function draw(f) {
        if (!ctx) return;
        const W = canvas.width, H = canvas.height;
        const cx = W / 2, cy = H / 2;

        // Background
        ctx.fillStyle = '#14101d';
        ctx.fillRect(0, 0, W, H);

        // Ground grid (world-anchored)
        const grid = 90;
        const ox = ((-f.camX % grid) + grid) % grid;
        const oy = ((-f.camY % grid) + grid) % grid;
        ctx.strokeStyle = 'rgba(120,90,160,0.16)';
        ctx.lineWidth = 1;
        ctx.beginPath();
        for (let x = ox - grid; x < W + grid; x += grid) { ctx.moveTo(x, 0); ctx.lineTo(x, H); }
        for (let y = oy - grid; y < H + grid; y += grid) { ctx.moveTo(0, y); ctx.lineTo(W, y); }
        ctx.stroke();

        // XP gems
        for (let i = 0; i < f.gems.length; i += 3) {
            const gx = f.gems[i], gy = f.gems[i + 1], big = f.gems[i + 2] > 0.5;
            const s = big ? 8 : 5;
            ctx.fillStyle = big ? '#39e6c3' : '#5fd3ff';
            ctx.beginPath();
            ctx.moveTo(gx, gy - s); ctx.lineTo(gx + s, gy); ctx.lineTo(gx, gy + s); ctx.lineTo(gx - s, gy);
            ctx.closePath(); ctx.fill();
        }

        // Holy aura ring
        if (f.auraRadius > 0) {
            const grad = ctx.createRadialGradient(cx, cy, f.auraRadius * 0.55, cx, cy, f.auraRadius);
            grad.addColorStop(0, 'rgba(255,210,90,0.05)');
            grad.addColorStop(1, 'rgba(255,180,60,0.22)');
            ctx.fillStyle = grad;
            ctx.beginPath(); ctx.arc(cx, cy, f.auraRadius, 0, Math.PI * 2); ctx.fill();
            ctx.strokeStyle = 'rgba(255,200,80,0.55)';
            ctx.lineWidth = 2;
            ctx.beginPath(); ctx.arc(cx, cy, f.auraRadius, 0, Math.PI * 2); ctx.stroke();
        }

        // Enemies: [x, y, r, kind, hpFrac]
        for (let i = 0; i < f.enemies.length; i += 5) {
            const x = f.enemies[i], y = f.enemies[i + 1], r = f.enemies[i + 2];
            const kind = f.enemies[i + 3], hp = f.enemies[i + 4];
            if (kind === 0) { ctx.fillStyle = '#7d5ba6'; }        // ghoul
            else if (kind === 1) { ctx.fillStyle = '#c65b8f'; }   // bat
            else { ctx.fillStyle = '#8f2d3a'; }                    // brute
            ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2); ctx.fill();
            // eyes
            ctx.fillStyle = '#ffdf6b';
            const eo = r * 0.35, er = Math.max(2, r * 0.14);
            ctx.beginPath(); ctx.arc(x - eo, y - r * 0.15, er, 0, Math.PI * 2); ctx.fill();
            ctx.beginPath(); ctx.arc(x + eo, y - r * 0.15, er, 0, Math.PI * 2); ctx.fill();
            if (hp < 1) {
                ctx.fillStyle = 'rgba(0,0,0,0.55)';
                ctx.fillRect(x - r, y - r - 9, r * 2, 4);
                ctx.fillStyle = '#e5484d';
                ctx.fillRect(x - r, y - r - 9, r * 2 * hp, 4);
            }
        }

        // Orbit blades
        ctx.fillStyle = '#d9dee8';
        for (let i = 0; i < f.blades.length; i += 2) {
            const x = f.blades[i], y = f.blades[i + 1];
            ctx.save();
            ctx.translate(x, y);
            ctx.rotate(f.elapsed * 9 + i);
            ctx.fillRect(-10, -3, 20, 6);
            ctx.restore();
        }

        // Projectiles
        ctx.fillStyle = '#ffd166';
        for (let i = 0; i < f.projectiles.length; i += 2) {
            ctx.beginPath(); ctx.arc(f.projectiles[i], f.projectiles[i + 1], 5, 0, Math.PI * 2); ctx.fill();
        }

        // Player
        ctx.globalAlpha = f.invuln ? 0.45 : 1;
        ctx.fillStyle = '#e5484d';
        ctx.beginPath(); ctx.arc(cx, cy, 16, 0, Math.PI * 2); ctx.fill();
        ctx.strokeStyle = '#ffb3b8';
        ctx.lineWidth = 2;
        ctx.beginPath(); ctx.arc(cx, cy, 16, 0, Math.PI * 2); ctx.stroke();
        // facing tick
        ctx.strokeStyle = '#ffffff';
        ctx.lineWidth = 3;
        ctx.beginPath();
        ctx.moveTo(cx, cy);
        ctx.lineTo(cx + f.faceX * 22, cy + f.faceY * 22);
        ctx.stroke();
        ctx.globalAlpha = 1;

        // Damage numbers: [x, y, value, crit, alpha]
        ctx.textAlign = 'center';
        for (let i = 0; i < f.texts.length; i += 5) {
            const x = f.texts[i], y = f.texts[i + 1], val = Math.round(f.texts[i + 2]);
            const crit = f.texts[i + 3] > 0.5, alpha = f.texts[i + 4];
            ctx.globalAlpha = Math.max(0, Math.min(1, alpha));
            ctx.font = crit ? 'bold 26px Arial' : 'bold 15px Arial';
            ctx.fillStyle = crit ? '#ffd60a' : '#ffffff';
            ctx.strokeStyle = 'rgba(0,0,0,0.7)';
            ctx.lineWidth = 3;
            ctx.strokeText(val, x, y);
            ctx.fillText(val, x, y);
        }
        ctx.globalAlpha = 1;

        // Touch joystick
        if (joy.active) {
            ctx.strokeStyle = 'rgba(255,255,255,0.35)';
            ctx.lineWidth = 2;
            ctx.beginPath(); ctx.arc(joy.ox, joy.oy, 46, 0, Math.PI * 2); ctx.stroke();
            ctx.fillStyle = 'rgba(255,255,255,0.45)';
            ctx.beginPath(); ctx.arc(joy.ox + joy.dx * 34, joy.oy + joy.dy * 34, 20, 0, Math.PI * 2); ctx.fill();
        }

        // HUD
        // XP bar (top)
        ctx.fillStyle = 'rgba(0,0,0,0.6)';
        ctx.fillRect(0, 0, W, 16);
        ctx.fillStyle = '#5fd3ff';
        ctx.fillRect(0, 0, W * f.xpFrac, 16);
        // HP bar (below XP)
        ctx.fillStyle = 'rgba(0,0,0,0.6)';
        ctx.fillRect(12, 24, 220, 16);
        ctx.fillStyle = '#e5484d';
        ctx.fillRect(12, 24, 220 * f.hpFrac, 16);
        ctx.strokeStyle = 'rgba(255,255,255,0.35)';
        ctx.strokeRect(12, 24, 220, 16);

        ctx.fillStyle = '#ffffff';
        ctx.font = 'bold 24px Arial';
        ctx.textAlign = 'center';
        ctx.fillText(f.timer, W / 2, 46);
        ctx.font = 'bold 17px Arial';
        ctx.textAlign = 'left';
        ctx.fillText('Lv ' + f.level, 14, 62);
        ctx.textAlign = 'right';
        ctx.fillText('Kills ' + f.kills, W - 14, 40);
        ctx.fillText('Enemies ' + f.enemyCount, W - 14, 62);
    }

    return { start: start, draw: draw };
})();
