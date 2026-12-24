import React from 'react';
import clsx from 'clsx';
import {Eye, Rotate3d, ScanBox} from 'lucide-react';
import styles from './styles.module.css';

const features = [
  {
    Icon: Rotate3d,
    title: 'Avatar components',
    description: (
      <>Convert physics, contacts, constraints and rotation animation. Carry over eye height,
        blink, visemes and first-person visibility.</>
    ),
  },
  {
    Icon: ScanBox,
    title: 'Clothing and controls',
    description: (
      <>Scan clothing with the avatar or select individual accessories. Add HVR Basis Comms
        to rebuild supported menu controls and VRM expressions in Vixxy.</>
    ),
  },
  {
    Icon: Eye,
    title: 'Conversion report',
    description: (
      <>Review rig warnings, approximations and skipped settings before writing changes.
        Each diagnostic has a code you can look up in the reference.</>
    ),
  },
];

// Decorative: each icon repeats its heading.
function Feature({Icon, title, description}) {
  return (
    <div className={clsx('col col--4')}>
      <div className="padding-horiz--md">
        <Icon className={styles.featureIcon} size={32} aria-hidden="true" />
        <h3>{title}</h3>
        <p>{description}</p>
      </div>
    </div>
  );
}

export default function HomepageFeatures() {
  return (
    <section className={styles.features}>
      <div className="container">
        <div className="row">
          {features.map((props, index) => (
            <Feature key={index} {...props} />
          ))}
        </div>
      </div>
    </section>
  );
}
