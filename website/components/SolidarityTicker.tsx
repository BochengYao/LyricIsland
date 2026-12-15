"use client";

import { Fragment, useState } from "react";
import type { Locale } from "@/data/site-copy";
import styles from "./SolidarityTicker.module.css";

const messages = ["Protect Children", "Stop Asian Hate", "World Peace"] as const;
const pauseLabels = {
  zh: "暂停公益横条滚动",
  zhHant: "暫停公益橫條捲動",
  en: "Pause solidarity banner scrolling",
  ja: "メッセージのスクロールを一時停止"
} satisfies Record<Locale, string>;

export function SolidarityTicker({ locale }: { locale: Locale }) {
  const [paused, setPaused] = useState(false);

  return (
    <div className={styles.bar} id="page-top" data-solidarity-ticker data-paused={paused}>
      <p className="srOnly" lang="en">{messages.join(". ")}.</p>
      <div className={styles.viewport} lang="en" aria-hidden="true">
        <div className={styles.track}>
          {[0, 1].map((group) => (
            <div className={styles.group} key={group}>
              {[0, 1, 2, 3].map((copy) => (
                <span className={styles.copy} key={copy}>
                  {messages.map((message) => (
                    <Fragment key={message}>{message}<span className={styles.dot}>·</span></Fragment>
                  ))}
                </span>
              ))}
            </div>
          ))}
        </div>
        <span className={styles.still}>{messages.join(" · ")}</span>
      </div>
      <button
        className={styles.pauseArea}
        type="button"
        aria-label={pauseLabels[locale]}
        aria-pressed={paused}
        onClick={() => setPaused((value) => !value)}
      />
    </div>
  );
}
