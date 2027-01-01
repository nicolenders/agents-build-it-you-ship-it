import { PageTitle } from '../components/Page';
import { useI18n } from '../i18n/i18n';
import { releaseNotes, type Block } from './releaseNotes';

/** REQ-011 */
export function WhatsNewPage() {
  const { t, language } = useI18n();
  return (
    <>
      <PageTitle>{t('whatsNew.title')}</PageTitle>
      {releaseNotes(language).map(({ version, blocks }) => (
        <article className="card notes" key={version} aria-label={version}>
          {blocks.map((block, index) => <Part key={index} block={block} />)}
        </article>
      ))}
    </>
  );
}

function Part({ block }: { block: Block }) {
  switch (block.kind) {
    case 'title': return <h2>{block.text}</h2>;
    case 'heading': return <h3>{block.text}</h3>;
    case 'text': return <p>{block.text}</p>;
    case 'list': return <ul>{block.items.map((item) => <li key={item}>{item}</li>)}</ul>;
  }
}
