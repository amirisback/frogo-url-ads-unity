// Frogo URL Ads for Unity — Documentation Interactive Script

const COLOR_SCHEME_KEY = "color-scheme";
const colorSchemeMeta = document.querySelector('meta[name="color-scheme"]');
const themeToggleBtn = document.getElementById("theme-toggle");
const darkMedia = window.matchMedia("(prefers-color-scheme: dark)");

function getSystemScheme() {
  return darkMedia.matches ? "dark" : "light";
}

function getStoredScheme() {
  try {
    const value = localStorage.getItem(COLOR_SCHEME_KEY);
    return value === "light" || value === "dark" ? value : null;
  } catch {
    return null;
  }
}

function getRenderedScheme() {
  return getStoredScheme() ?? getSystemScheme();
}

function applyScheme(value) {
  if (!colorSchemeMeta) return;
  colorSchemeMeta.content = value ?? "light dark";
}

function toggleTheme() {
  const target = getRenderedScheme() === "dark" ? "light" : "dark";
  const next = target === getSystemScheme() ? null : target;
  try {
    if (next) {
      localStorage.setItem(COLOR_SCHEME_KEY, next);
    } else {
      localStorage.removeItem(COLOR_SCHEME_KEY);
    }
  } catch {
    // Still apply in-memory even if storage is unavailable
  }
  applyScheme(next);
}

if (themeToggleBtn) {
  themeToggleBtn.addEventListener("click", toggleTheme);
}

window.addEventListener("storage", (event) => {
  if (event.key !== COLOR_SCHEME_KEY) return;
  applyScheme(getStoredScheme());
});

// Clone desktop TOC into mobile drawer
const desktopToc = document.getElementById("desktop-toc");
const mobileNavMount = document.getElementById("mobile-nav-mount");
if (desktopToc && mobileNavMount) {
  const mobileList = desktopToc.cloneNode(true);
  mobileList.removeAttribute("id");
  mobileList.setAttribute("aria-label", "Mobile table of contents");
  mobileNavMount.appendChild(mobileList);
}

// Mobile Navigation Drawer (<dialog> + scroll-snap swipe)
const drawer = document.getElementById("drawer");
const openBtn = document.getElementById("drawer-open");
const closeBtn = document.getElementById("drawer-close");

if (drawer && openBtn && closeBtn) {
  const scroller = drawer.querySelector(".Drawer-scroller");
  const sheet = drawer.querySelector(".Drawer-sheet");

  async function openDrawer() {
    drawer.showModal();
    if (!CSS.supports("scroll-initial-target", "nearest")) {
      scroller.scrollTo({ left: scroller.offsetWidth, behavior: "instant" });
      await new Promise((resolve) =>
        requestAnimationFrame(() => requestAnimationFrame(resolve))
      );
    }
    scroller.scrollTo({ left: 0, behavior: "auto" });
  }

  function closeDrawer() {
    scroller.scrollTo({ left: scroller.offsetWidth, behavior: "auto" });
  }

  function onDrawerOpened() {
    openBtn.setAttribute("aria-expanded", "true");
  }

  function onDrawerClosed() {
    if (drawer.open) drawer.close();
    openBtn.setAttribute("aria-expanded", "false");
  }

  const visibleThreshold = 1 / Math.max(window.innerWidth, 1);
  const drawerObserver = new IntersectionObserver(
    (entries) => {
      const entry = entries.at(-1);
      if (!entry) return;
      if (entry.intersectionRatio < visibleThreshold) onDrawerClosed();
      if (entry.intersectionRatio === 1) onDrawerOpened();
    },
    { root: drawer, threshold: [visibleThreshold, 1] }
  );
  drawerObserver.observe(sheet);

  if (!CSS.supports("animation-timeline: scroll()")) {
    scroller.addEventListener("scroll", () => {
      const width = Math.max(sheet.offsetWidth, 1);
      const ratio = Math.min(1, Math.max(0, 1 - scroller.scrollLeft / width));
      drawer.style.setProperty("--drawer-backdrop", String(ratio));
    });
  }

  openBtn.addEventListener("click", openDrawer);
  closeBtn.addEventListener("click", closeDrawer);

  drawer.addEventListener("click", (event) => {
    if (!sheet.contains(event.target)) {
      closeDrawer();
      return;
    }
    if (event.target.closest("a[href^='#']")) {
      closeDrawer();
    }
  });

  drawer.addEventListener("cancel", (event) => {
    if (event.cancelable) {
      event.preventDefault();
      closeDrawer();
    }
  });
}

// Scrollspy active link sync (native scroll-target-group + IntersectionObserver fallback)
const navLinks = desktopToc ? Array.from(desktopToc.querySelectorAll("a[href^='#']")) : [];
const sections = Array.from(document.querySelectorAll("main section[id]"));

if (navLinks.length > 0 && sections.length > 0) {
  if (CSS.supports("scroll-target-group: auto")) {
    const syncAriaCurrent = () => {
      const currentLink = desktopToc.querySelector("a:target-current");
      navLinks.forEach((link) => {
        link.setAttribute("aria-current", link === currentLink ? "true" : "false");
      });
    };
    syncAriaCurrent();
    document.addEventListener("scrollend", syncAriaCurrent);
  } else {
    const spyObserver = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (!entry.isIntersecting) return;
          const id = entry.target.getAttribute("id");
          navLinks.forEach((link) => {
            const isActive = link.getAttribute("href") === `#${id}`;
            link.classList.toggle("target-current", isActive);
            link.setAttribute("aria-current", isActive ? "true" : "false");
          });
        });
      },
      { rootMargin: "-40% 0px -50% 0px", threshold: 0 }
    );
    sections.forEach((section) => spyObserver.observe(section));
  }
}

// Sidebar search filter + '/' shortcut
const searchInput = document.getElementById("docs-search");
const searchEmpty = document.getElementById("search-empty");

if (searchInput && desktopToc) {
  const sectionTextById = new Map(
    sections.map((section) => [section.id, section.textContent.toLowerCase()])
  );
  const navItems = Array.from(desktopToc.querySelectorAll("li"));

  function filterNav() {
    const query = searchInput.value.trim().toLowerCase();
    let visibleCount = 0;

    navItems.forEach((item) => {
      const link = item.querySelector("a[href^='#']");
      if (!link) return;
      const id = link.getAttribute("href").slice(1);
      const label = link.textContent.toLowerCase();
      const body = sectionTextById.get(id) ?? "";
      const match = query === "" || label.includes(query) || body.includes(query);
      item.classList.toggle("hidden-by-search", !match);
      if (match) visibleCount += 1;
    });

    desktopToc.querySelectorAll(".nav-group").forEach((group) => {
      const hasVisible = group.querySelector("li:not(.hidden-by-search)") !== null;
      group.style.display = hasVisible ? "" : "none";
    });

    if (searchEmpty) {
      searchEmpty.classList.toggle("visible", visibleCount === 0);
    }
  }

  searchInput.addEventListener("input", filterNav);

  document.addEventListener("keydown", (event) => {
    const active = document.activeElement;
    const isTyping =
      active &&
      (active.tagName === "INPUT" ||
        active.tagName === "TEXTAREA" ||
        active.tagName === "SELECT" ||
        active.isContentEditable);
    if (event.key === "/" && !isTyping && !event.ctrlKey && !event.metaKey) {
      event.preventDefault();
      searchInput.focus();
    } else if (event.key === "Escape" && active === searchInput) {
      searchInput.value = "";
      filterNav();
      searchInput.blur();
    }
  });
}

// Copy-to-clipboard for code blocks
document.addEventListener("click", async (event) => {
  const button = event.target.closest("[data-copy]");
  if (!button) return;
  const block = button.closest(".code-block");
  const code = block?.querySelector("pre code");
  if (!code) return;

  try {
    await navigator.clipboard.writeText(code.textContent);
    const original = button.textContent;
    button.textContent = "Copied!";
    button.classList.add("copied");
    window.setTimeout(() => {
      button.textContent = original;
      button.classList.remove("copied");
    }, 1500);
  } catch {
    button.textContent = "Select & Copy";
  }
});

// Interactive Config Generator
const cfgRotation = document.getElementById("cfg-rotation");
const cfgClick = document.getElementById("cfg-click");
const cfgDelay = document.getElementById("cfg-delay");
const cfgDelayVal = document.getElementById("cfg-delay-val");
const cfgTimeout = document.getElementById("cfg-timeout");
const cfgFallback = document.getElementById("cfg-fallback");
const cfgFallbackVal = document.getElementById("cfg-fallback-val");
const cfgCooldown = document.getElementById("cfg-cooldown");
const cfgMaxImp = document.getElementById("cfg-max-imp");
const cfgDomains = document.getElementById("cfg-domains");
const cfgHttp = document.getElementById("cfg-http");
const cfgDebug = document.getElementById("cfg-debug");
const cfgNative = document.getElementById("cfg-native");
const cfgOutput = document.getElementById("cfg-output");

function clamp(val, min, max) {
  return Math.min(max, Math.max(min, val));
}

function resolveDomainsLine(preset) {
  switch (preset) {
    case "AllDomains":
      return "        .AllowedDomains(AffiliatePlatformInfo.AllDomains)";
    case "Shopee":
      return "        .AllowedDomains(AffiliatePlatform.Shopee.GetDefaultDomains())";
    case "Tokopedia":
      return "        .AllowedDomains(AffiliatePlatform.Tokopedia.GetDefaultDomains())";
    case "TikTok":
      return "        .AllowedDomains(AffiliatePlatform.TikTok.GetDefaultDomains())";
    default:
      return null;
  }
}

function renderConfigSnippet() {
  if (!cfgOutput) return;

  const rotation = cfgRotation.value;
  const click = cfgClick.value;
  const delay = clamp(parseInt(cfgDelay.value, 10) || 0, 0, 5);
  const timeout = clamp(parseInt(cfgTimeout.value, 10) || 10000, 3000, 30000);
  const fallback = clamp(parseInt(cfgFallback.value, 10) || 0, 0, 5);
  const cooldown = Math.max(0, parseInt(cfgCooldown.value, 10) || 0);
  const maxImp = parseInt(cfgMaxImp.value, 10) || 0;
  const allowHttp = cfgHttp.checked;
  const debugLog = cfgDebug.checked;
  const useNative = cfgNative.checked;

  cfgDelayVal.textContent = `${delay}s`;
  cfgFallbackVal.textContent = String(fallback);

  const lines = [
    "UrlAdsSdk.Initialize(builder =>",
    "{",
    "    builder",
    "        .AdSources(adItems)",
    `        .RotationStrategy(RotationStrategy.${rotation})`,
    `        .ClickBehavior(ClickBehavior.${click})`,
    `        .DefaultCloseDelaySeconds(${delay})`,
    `        .LoadTimeoutMillis(${timeout}L)`,
    `        .MaxFallbackAttempts(${fallback})`,
    `        .CooldownSeconds(${cooldown})`,
    `        .MaxImpressionsPerSession(${maxImp > 0 ? maxImp : "null"})`,
    `        .AllowHttp(${allowHttp ? "true" : "false"})`
  ];

  const domainLine = resolveDomainsLine(cfgDomains.value);
  if (domainLine) lines.push(domainLine);

  lines.push(`        .EnableDebugLogging(${debugLog ? "Debug.isDebugBuild" : "false"});`);
  lines.push(useNative ? "});" : "}, useNativeAndroidBridge: false);");

  cfgOutput.textContent = lines.join("\n");
}

[
  cfgRotation,
  cfgClick,
  cfgDelay,
  cfgTimeout,
  cfgFallback,
  cfgCooldown,
  cfgMaxImp,
  cfgDomains,
  cfgHttp,
  cfgDebug,
  cfgNative
].forEach((el) => {
  if (!el) return;
  el.addEventListener("input", renderConfigSnippet);
  el.addEventListener("change", renderConfigSnippet);
});

renderConfigSnippet();
