---
sidebar_position: 10
---

# Contacts

A VRChat contact sender marks a region with tags. A receiver with a matching tag can detect it.
Watari writes `BasisContactSender` and `BasisContactReceiver` components for spheres and capsules.

## What carries over

- The centre, radius and capsule height. A rotated capsule uses a child named `Contact axis`
  because Basis aligns capsules with the object's local Y axis.
- The contact root, tags, receiver parameter and filters for self, other avatars and the world.
  When the root differs from the source object, the root's active state controls the contact.
- Constant, On Enter and Proximity receiver modes. On Enter produces a 0.2 second pulse.
  The source minimum velocity does not carry over.

## Body tags

Watari translates [left and right body tags](https://creators.vrchat.com/common-components/contacts/built-in-contact-tags/)
on both senders and receivers. For example, `HandL` becomes `HandLeft`. The same applies to
`Finger` and `Foot`. A tag such as `FingerIndexR` stays specific and needs an explicit sender.

[VRChat matches tag case](https://creators.vrchat.com/common-components/contacts/). Basis
ignores case, so two tags such as `Touch` and `touch` can activate the same receiver.

## What the receiver drives

The receiver still detects touch without HVR. With [HVR Basis Comms](../installation.md),
the local avatar can forward a named value to its variable store and publish it over OSC
when enabled. Comms ignores parameter names longer than 128 characters.

Watari does not recreate animator transitions. If a touch changed a costume, check both the
receiver's output and the control that should respond to it.

## Skipped settings

Boxes, local-only contacts and unsupported content filters are skipped. Watari checks the first
16 tags and rejects blank entries and tags with surrounding whitespace. A contact with no usable
tags is skipped because an empty Basis receiver filter would match every tag.

Face proximity, material writes and advanced collision parameters are reported separately.
See [contact diagnostics](../reading-the-report.md#contacts).

## Converting again

The replacement check uses the target object, sender or receiver type, centre and ordered tags.
Receivers also need the same parameter. Review the replacement prompt if a manually added contact
matches those fields. Undo also removes any new axis object.
