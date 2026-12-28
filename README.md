# SwarmToM: Digital Twin for Drone Swarm Security

**By Sarim Rasheed** | Research project | August 2026 to October 2026

SwarmToM is a Unity simulation (digital twin) for studying the security of LLM-guided drone swarms. It looks at one question: how can a swarm tell that one of its drones has been hijacked when that drone still flies normally?

![SwarmToM simulation with four drones surveying their sectors](docs/hero.png)

> The research behind this project is unpublished, so some source files are private and have been removed from the commit history. Some older commits show only their message, and earlier README versions were shortened. What is here will not run as a full Unity project.

## What I built

- A Unity simulation of a drone swarm that deploys, splits an area into sectors and surveys it.
- A detector that finds hijacked drones by comparing their behaviour with what they claim to be doing.
- Control panels to launch the swarm, trigger a simulated attack and respond to a flagged drone.
- A live event log and monitoring graph.
- A Python pipeline that tests how small, locally hosted LLMs respond to prompt injection attacks, run on Qwen3-4B.

## Tech stack

Unity, C#, Python, llama.cpp, Qwen3-4B

## Topics

LLM security, prompt injection, multi-agent systems, drone swarms, digital twin, simulation

## Status

Research paper in preparation. Everything here runs in simulation only, not on physical drones.

## Code access

This repo includes part of the simulation code: the city scene, drone formations and some interface panels. For a walkthrough or live demo, contact me:

- Email: rasheedsarim4@gmail.com
- LinkedIn: [linkedin.com/in/sarim-rasheed01](https://www.linkedin.com/in/sarim-rasheed01)

## Rights

Copyright 2026 Sarim Rasheed. All rights reserved. No permission is given to copy, reuse or redistribute this material.
