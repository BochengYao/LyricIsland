import { PreviewLink, PreviewPanel } from "@/components/PreviewGlass";
import Link from "next/link";
import { preload } from "react-dom";
import { AnimatedFaqItem } from "@/components/AnimatedFaqItem";
import { ExternalArrow } from "@/components/ExternalArrow";
import { IslandDemo } from "@/components/IslandDemo";
import { LanguageSwitcher } from "@/components/LanguageSwitcher";
import { LiquidGlassNavSurface } from "@/components/LiquidGlassNavSurface";
import { LyricDockShowcase } from "@/components/LyricDockShowcase";
import { ModuleComposer } from "@/components/ModuleComposer";
import { PlayerOrbit } from "@/components/PlayerOrbit";
import { RecognitionBubble } from "@/components/RecognitionBubble";
import { ResponsiveImage } from "@/components/ResponsiveImage";
import { SelectiveTextReveal } from "@/components/SelectiveTextReveal";
import { SmoothSectionScroll } from "@/components/SmoothSectionScroll";
import {
  copyByLocale,
  displayBrand,
  localePath,
  microsoftStoreUrl,
  type LocalizedPage,
  type Locale
} from "@/data/site-copy";

const githubUrl = "https://github.com/BochengYao/LyricHover";
const secondaryMonitorFixUrl =
  "https://github.com/BochengYao/LyricIsland/commit/807b7e71caa2150175ccb5b6b9dd3e4ae6b49fcf";
const heroSrcSet = [640, 960, 1280, 2560]
  .map((width) => {
    const hashes: Record<number, string> = {
      640: "539e9c76",
      960: "3c8fca86",
      1280: "16548e07",
      2560: "439a97c7",
    };
    return `/images/responsive/product-hero-${width}.${hashes[width]}.webp ${width}w`;
  })
  .join(", ");
const experienceImages: Record<string, { srcSet: string; placeholder: string }> = {
  "/images/experience-playback.jpg": {
    srcSet: [480, 640, 960]
      .map((width) => `/images/responsive/experience-playback-${width}.${({ 480: "25ed436c", 640: "f0f0b6ae", 960: "1c26eed9" } as Record<number, string>)[width]}.webp ${width}w`)
      .join(", "),
    placeholder: "/images/responsive/experience-playback-placeholder.8ba4feff.webp",
  },
  "/images/experience-idle.png": {
    srcSet: [480, 640, 960]
      .map((width) => `/images/responsive/experience-idle-${width}.${({ 480: "3cf9ad5a", 640: "7382759d", 960: "79fcf976" } as Record<number, string>)[width]}.webp ${width}w`)
      .join(", "),
    placeholder: "/images/responsive/experience-idle-placeholder.09ee9ddc.webp",
  },
  "/images/experience-pointer.png": {
    srcSet: [480, 640, 960]
      .map((width) => `/images/responsive/experience-pointer-${width}.${({ 480: "97243483", 640: "4ce184d7", 960: "9544abde" } as Record<number, string>)[width]}.webp ${width}w`)
      .join(", "),
    placeholder: "/images/responsive/experience-pointer-placeholder.b2fe4b94.webp",
  },
};

type Props = {
  locale: Locale;
};

export function Eyebrow({
  children,
  reveal = false
}: {
  children: React.ReactNode;
  reveal?: boolean;
}) {
  return (
    <p className="eyebrow" data-text-reveal={reveal ? "eyebrow" : undefined}>
      <span aria-hidden="true">•</span>
      {children}
    </p>
  );
}

export function LogoLockup({ locale = "zh" }: { locale?: Locale }) {
  return (
    <span className="logoLockup">
      <ResponsiveImage
        fallbackSrc="/images/app-logo.png"
        srcSet="/images/responsive/app-logo-96.4db9ec5f.webp 96w, /images/responsive/app-logo-192.1cf078d7.webp 192w"
        placeholderSrc="/images/responsive/app-logo-placeholder.5c74eab0.webp"
        alt=""
        width={42}
        height={42}
        sizes="42px"
        loading="eager"
        className="logoImage"
      />
      <span>
        <strong>{displayBrand(locale)}</strong>
        <small>Lyric Hover</small>
      </span>
    </span>
  );
}

export function PrimaryNavigation({
  locale,
  homeHref = localePath(locale, "home"),
  page = "home",
  liquidGlass = process.env.NEXT_PUBLIC_LIQUID_GLASS_PREVIEW === "1",
}: {
  locale: Locale;
  homeHref?: string;
  page?: LocalizedPage;
  liquidGlass?: boolean;
}) {
  const copy = copyByLocale[locale];
  const navigation = copy.nav.map((item) => item.href === "#main" ? { ...item, href: homeHref } : item);

  const renderLabel = (item: (typeof navigation)[number]) => (
    <>
      {item.kind === "feature" ? (
        <span className="navFeatureText" aria-label={item.label}>
          {Array.from(item.label).map((character, index) => (
            <span aria-hidden="true" key={`${character}-${index}`}>{character}</span>
          ))}
        </span>
      ) : item.label}
      {item.kind === "store" && (
        <ExternalArrow className="navExternalArrow" variant="nav" />
      )}
    </>
  );

  return (
    <header className={liquidGlass ? "siteHeader siteHeader--liquidGlass" : "siteHeader"}>
      <nav className="floatingNav" aria-label={copy.navLabel}>
        {liquidGlass && <LiquidGlassNavSurface />}
        <Link href={localePath(locale, "home")} className="brandLink">
          <LogoLockup locale={locale} />
        </Link>

        <div className="desktopNavLinks">
          {navigation.map((item) => (
            <a
              key={item.href}
              href={item.href}
              aria-current={page !== "home" && item.href === localePath(locale, page) ? "page" : undefined}
              className={
                item.kind === "feature"
                  ? "navFeatureLink"
                  : item.kind === "store"
                    ? "navStoreLink"
                    : undefined
              }
              target={item.external ? "_blank" : undefined}
              rel={item.external ? "noreferrer" : undefined}
            >
              {renderLabel(item)}
            </a>
          ))}
        </div>

        <div className="navActions">
          <LanguageSwitcher locale={locale} page={page} />
          <details className="mobileMenu">
            <summary aria-label={copy.menuLabel}>
              <span />
              <span />
            </summary>
            <div className="mobileMenuPanel">
              <PreviewPanel />
              {navigation.map((item) => (
                <a
                  key={item.href}
                  href={item.href}
                  aria-current={page !== "home" && item.href === localePath(locale, page) ? "page" : undefined}
                  className={
                    item.kind === "feature"
                      ? "navFeatureLink"
                      : item.kind === "store"
                        ? "navStoreLink"
                        : undefined
                  }
                  target={item.external ? "_blank" : undefined}
                  rel={item.external ? "noreferrer" : undefined}
                >
                  {renderLabel(item)}
                </a>
              ))}
              <LanguageSwitcher locale={locale} page={page} />
            </div>
          </details>
        </div>
      </nav>
    </header>
  );
}

export function SitePage({ locale }: Props) {
  const copy = copyByLocale[locale];
  const liquidGlassPreview = process.env.NEXT_PUBLIC_LIQUID_GLASS_PREVIEW === "1";
  preload("/images/responsive/product-hero-1280.16548e07.webp", {
    as: "image",
    type: "image/webp",
    fetchPriority: "high",
    imageSrcSet: heroSrcSet,
    imageSizes: "(min-width: 1440px) 1280px, calc(100vw - 48px)",
  });

  return (
    <>
      <a className="skipLink" href="#main">
        {locale === "zh" ? "跳到主要内容" : locale === "zhHant" ? "跳至主要內容" : locale === "ja" ? "メインコンテンツへ移動" : "Skip to main content"}
      </a>

      <SmoothSectionScroll liquidGlassPreview={liquidGlassPreview} />
      <SelectiveTextReveal />

      <PrimaryNavigation
        locale={locale}
        homeHref="#main"
        liquidGlass={liquidGlassPreview}
      />

      <main id="main">
        <section className="hero sectionContainer" data-snap-section>
          <div className="heroGrid">
            <div>
              <h1 data-text-reveal="title">{copy.heroTitle}</h1>
            </div>
            <div className="heroSupport">
              <p data-text-reveal="body">{copy.heroBody}</p>
              <div className="buttonRow">
                <PreviewLink
                  className="button buttonPrimary"
                  href={microsoftStoreUrl}
                  target="_blank"
                  rel="noreferrer"
                >
                  {copy.storeLabel}
                  <ExternalArrow />
                </PreviewLink>
              </div>
            </div>
          </div>

          <div className="heroMedia" id={liquidGlassPreview ? "glass-over-hero" : undefined}>
            <ResponsiveImage
              fallbackSrc="/images/product-hero-v2-2x.png"
              srcSet={heroSrcSet}
              placeholderSrc="/images/responsive/product-hero-placeholder.30a986f0.webp"
              alt={copy.heroImageAlt}
              width={4000}
              height={1334}
              loading="eager"
              fetchPriority="high"
              sizes="(min-width: 1440px) 1280px, calc(100vw - 48px)"
              className="heroMediaImage"
            />
          </div>
        </section>

        <RecognitionBubble
          label={copy.recognition.label}
          summary={copy.recognition.summary}
          linkLabel={copy.recognition.link}
          dismissLabel={copy.recognition.dismissLabel}
          href={secondaryMonitorFixUrl}
        />

        <section
          className="experienceSection"
          id="experience"
          data-snap-section
          data-wheel-scroll="native"
        >
          <div className="sectionContainer experienceIntro">
            {copy.experience.eyebrow && (
              <Eyebrow reveal>{copy.experience.eyebrow}</Eyebrow>
            )}
            <div className="sectionTitleGrid">
              <h2 data-text-reveal="title">{copy.experience.title}</h2>
              <p data-text-reveal="body">{copy.experience.body}</p>
            </div>
          </div>

          <div className="orbitCanvas">
            <span className="watermark" aria-hidden="true">
              {copy.experience.watermark}
            </span>
            <svg
              className="orbitLine"
              viewBox="0 0 1440 920"
              preserveAspectRatio="none"
              aria-hidden="true"
            >
              <path d="M -80 390 C 220 80, 460 760, 730 420 S 1190 70, 1530 470" />
              <path d="M 80 850 C 380 610, 640 940, 910 690 S 1260 520, 1480 780" />
            </svg>
            <div className="orbitCards sectionContainer">
              {copy.experience.items.map((item, index) => (
                <article className={"orbitCard orbitCard" + (index + 1)} key={item.title}>
                  <div className="portraitWrap">
                    <ResponsiveImage
                      fallbackSrc={item.image}
                      srcSet={experienceImages[item.image].srcSet}
                      placeholderSrc={experienceImages[item.image].placeholder}
                      alt={item.imageAlt}
                      width={960}
                      height={960}
                      fill
                      sizes="(max-width: 767px) 240px, 320px"
                      className="portraitImage"
                      placeholderPosition={item.imagePosition}
                      style={{ objectPosition: item.imagePosition }}
                    />
                  </div>
                  <div className="orbitCopy">
                    <Eyebrow>{item.tag}</Eyebrow>
                    <h3>{item.title}</h3>
                    <p>{item.body}</p>
                  </div>
                </article>
              ))}
            </div>
          </div>
        </section>

        <section className="demoSection" id="demo" data-snap-section>
          <div className="sectionContainer sectionTitleGrid">
            <div>
              <Eyebrow reveal>{copy.demo.eyebrow}</Eyebrow>
              <h2 data-text-reveal="title">{copy.demo.title}</h2>
            </div>
            <p data-text-reveal="body">{copy.demo.body}</p>
          </div>
          <div className="sectionContainer">
            <IslandDemo copy={copy.demo} />
          </div>
        </section>

        <LyricDockShowcase copy={copy.lyricDock} />

        <section
          className="modulesSection"
          id="modules"
          data-snap-section
          data-staged-scroll="true"
        >
          <div className="sectionContainer modulesGrid">
            <div className="modulesCopy">
              <Eyebrow reveal>{copy.modules.eyebrow}</Eyebrow>
              <h2 data-text-reveal="title">
                {copy.modules.title.split("\n").map((line, index) => (
                  <span
                    className={
                      locale === "zh" && index === 1
                        ? "modulesTitleLine modulesTitleLineNoWrap"
                        : "modulesTitleLine"
                    }
                    key={line}
                  >
                    {line}
                  </span>
                ))}
              </h2>
              <p data-text-reveal="body">{copy.modules.body}</p>
            </div>
            <ModuleComposer
              label={copy.modules.title}
              names={copy.modules.names}
              imageAlt={copy.modules.imageAlt}
            />
          </div>
        </section>

        <section
          className="compatibilitySection"
          id="players"
          data-snap-section
          data-wheel-snap="direct"
        >
          <div className="sectionContainer compatibilityInner">
            <div className="sectionTitleGrid">
              <h2 data-text-reveal="title">{copy.compatibility.title}</h2>
              <div>
                <p data-text-reveal="body">{copy.compatibility.body}</p>
                <p className="finePrint">{copy.compatibility.note}</p>
              </div>
            </div>
            <PlayerOrbit label={copy.compatibility.title} players={copy.compatibility.players} />
          </div>
        </section>

        <section
          className="sourcesSection"
          data-snap-section
          data-wheel-scroll="native"
        >
          <div className="sectionContainer sourcesPanel">
            <div className="sourcesIntro">
              <Eyebrow reveal>{copy.sources.eyebrow}</Eyebrow>
              <h2 data-text-reveal="title">{copy.sources.title}</h2>
              <p data-text-reveal="body">{copy.sources.body}</p>
            </div>
            <div className="factList">
                {copy.sources.facts.map((fact) => (
                  <article key={fact.label}>
                    <strong>{fact.value}</strong>
                    <h3>{fact.label}</h3>
                    <p>{fact.detail}</p>
                  </article>
                ))}
                <p className="sourcesNote">{copy.sources.note}</p>
              </div>
          </div>
        </section>

        <section className="faqSection" id="faq" data-snap-section>
          <div className="sectionContainer faqGrid">
            <div>
              <Eyebrow reveal>{copy.faq.eyebrow}</Eyebrow>
              <h2 data-text-reveal="title">{copy.faq.title}</h2>
            </div>
            <div className="faqList">
              {copy.faq.items.map((item) => (
                <AnimatedFaqItem
                  key={item.question}
                  question={item.question}
                  answer={item.answer}
                />
              ))}
            </div>
          </div>
        </section>

        <section className="closingSection" data-snap-section>
          <div className="sectionContainer closingPanel">
            <Eyebrow reveal>{copy.closing.eyebrow}</Eyebrow>
            <h2 data-text-reveal="title">{copy.closing.title}</h2>
            <p data-text-reveal="body">{copy.closing.body}</p>
            <div className="buttonRow">
              <PreviewLink
                className="button buttonPrimary"
                href={githubUrl}
                target="_blank"
                rel="noreferrer"
              >
                {copy.closing.button}
                <ExternalArrow />
              </PreviewLink>
              <PreviewLink
                className="button buttonSecondary"
                href={microsoftStoreUrl}
                target="_blank"
                rel="noreferrer"
              >
                {copy.closing.storeButton}
                <ExternalArrow />
              </PreviewLink>
            </div>
          </div>
        </section>
      </main>

      <footer
        className="siteFooter"
        data-snap-section
        data-wheel-scroll="native"
      >
        <div className="sectionContainer">
          <div className="footerTop">
            <div>
              <LogoLockup locale={locale} />
              <h2>{copy.footer.title}</h2>
            </div>
            <div className="footerColumn">
              <h3>{copy.footer.product}</h3>
              {copy.footer.productLinks.map((link) => (
                <a href={link.href} key={link.href}>
                  {link.label}
                </a>
              ))}
            </div>
            <div className="footerColumn">
              <h3>{copy.footer.resources}</h3>
              {copy.footer.resourceLinks.map((link) =>
                link.href.startsWith("http") ? (
                  <a href={link.href} target="_blank" rel="noreferrer" key={link.href}>
                    {link.label}
                    <ExternalArrow />
                  </a>
                ) : (
                  <Link href={link.href} key={link.href}>
                    {link.label}
                  </Link>
                )
              )}
            </div>
          </div>
          <div className="footerBottom">
            <span>{copy.footer.copyright}</span>
            <span>{copy.footer.note}</span>
          </div>
        </div>
      </footer>
    </>
  );
}
