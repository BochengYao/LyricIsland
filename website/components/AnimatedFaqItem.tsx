"use client";

import { useId, useState } from "react";

import {
  GlassAccordion, GlassAccordionItem, GlassAccordionTrigger, GlassAccordionContent
} from "@/lib/vendor/bilal-glass/glass-accordion";

type Props = {
  question: string;
  answer: string;
};

export function FaqList({ items }: { items: Props[] }) {
  if (process.env.NEXT_PUBLIC_LIQUID_GLASS_PREVIEW !== "1") {
    return <div className="faqList">{items.map(item => <AnimatedFaqItem key={item.question} {...item} />)}</div>;
  }

  return (
    <GlassAccordion variant="tiles" className="faqList glassFaq"
      optics={{ tintColor: "#f3f0ee", dark: { tintColor: "#141413" } }}>
      {items.map(item => (
        <GlassAccordionItem key={item.question} value={item.question}>
          <GlassAccordionTrigger className="glassQuestion">{item.question}</GlassAccordionTrigger>
          <GlassAccordionContent className="glassAnswer">{item.answer}</GlassAccordionContent>
        </GlassAccordionItem>
      ))}
    </GlassAccordion>
  );
}

function AnimatedFaqItem({ question, answer }: Props) {
  const [open, setOpen] = useState(false);
  const identifier = useId().replace(/:/g, "");
  const buttonId = `faq-button-${identifier}`;
  const answerId = `faq-answer-${identifier}`;

  return (
    <div className={`faqItem${open ? " isOpen" : ""}`}>
      <h3 className="faqQuestion">
        <button
          id={buttonId}
          type="button"
          aria-expanded={open}
          aria-controls={answerId}
          onClick={() => setOpen((current) => !current)}
        >
          {question}
          <span className="faqPlus" aria-hidden="true">+</span>
        </button>
      </h3>
      <div
        id={answerId}
        className="faqAnswer"
        role="region"
        aria-labelledby={buttonId}
        aria-hidden={!open}
      >
        <div>
          <p>{answer}</p>
        </div>
      </div>
    </div>
  );
}
