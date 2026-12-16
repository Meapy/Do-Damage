//! Item moves the server hasn't answered yet (`InvSwap`, `InvDrop`).
//!
//! A move shows at once, before the server has made it. A tick on its way meanwhile can still
//! carry the slots as an earlier move left them: swapping two weapons back and forth, the first
//! swap's tick put the weapon just put away back in our hands for a moment, and we fired it. The
//! server answers every move in order (`InvResult`) and sends what the slots hold in the tick
//! after, so until a move's answer ticks leave its slots alone.

use bsk_proto::NewTick;
use bsk_world::World;
use std::collections::VecDeque;

/// A move with no answer by now never gets one (dropping an item mid-trade), in ms.
const FORGET_AFTER: i32 = 3000;

#[derive(Default)]
pub struct Swaps {
    /// When each was sent, and its slots as (object id, stat), oldest first.
    waiting: VecDeque<(i32, Vec<(i32, u8)>)>,
}

impl Swaps {
    /// A move of these slots (object id, slot) was just sent.
    pub fn sent(&mut self, now: i32, slots: &[(i32, u8)]) {
        let stats = slots.iter().map(|&(owner, slot)| (owner, crate::hud::slot_stat(slot)));
        // the potion stacks (254, 255) are counts, which add up on their own
        self.waiting.push_back((now, stats.filter(|s| s.1 != crate::hud::stat::NONE).collect()));
    }

    /// The server answered the oldest move: the next tick has its slots right.
    pub fn answered(&mut self) {
        self.waiting.pop_front();
    }

    /// Another world: its answers won't come.
    pub fn clear(&mut self) {
        self.waiting.clear();
    }

    /// `World::apply_new_tick`, but for the slots of the moves still waiting.
    pub fn apply_new_tick(&mut self, world: &mut World, tick: &NewTick, now: i32) {
        while self.waiting.front().is_some_and(|w| now - w.0 > FORGET_AFTER) {
            self.waiting.pop_front();
        }
        let shown: Vec<_> = self
            .waiting
            .iter()
            .flat_map(|w| &w.1)
            .filter_map(|&(owner, stat)| Some((owner, stat, world.objects.get(&owner)?.stats.get(&stat)?.clone())))
            .collect();
        world.apply_new_tick(tick, now);
        for (owner, stat, value) in shown {
            if let Some(o) = world.objects.get_mut(&owner) {
                o.stats.insert(stat, value);
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use bsk_proto::{List16, ObjectData, ObjectStatus, StatData, StatValue, Update, WorldPos};

    const ME: i32 = 7;
    const BOW: i32 = 0xa01;
    const STAFF: i32 = 0xa02;

    fn status(weapon: i32, spare: i32) -> ObjectStatus {
        let stat = |slot, item| StatData { id: crate::hud::slot_stat(slot), value: StatValue::Int(item) };
        ObjectStatus { object_id: ME, pos: WorldPos { x: 5.0, y: 5.0 }, stats: List16(vec![stat(0, weapon), stat(4, spare)]) }
    }

    fn tick(weapon: i32, spare: i32) -> NewTick {
        NewTick { tick_id: 1, tick_time: 100, statuses: List16(vec![status(weapon, spare)]) }
    }

    fn weapon(w: &World) -> i32 {
        w.objects[&ME].stat_int(crate::hud::slot_stat(0)).unwrap()
    }

    /// What `Game::inv_swap` does: the swap shows at once.
    fn swap(w: &mut World, swaps: &mut Swaps, now: i32) {
        swaps.sent(now, &[(ME, 0), (ME, 4)]);
        let o = w.objects.get_mut(&ME).unwrap();
        let (a, b) = (o.stats[&crate::hud::slot_stat(0)].clone(), o.stats[&crate::hud::slot_stat(4)].clone());
        o.stats.insert(crate::hud::slot_stat(0), b);
        o.stats.insert(crate::hud::slot_stat(4), a);
    }

    fn world() -> World {
        let mut w = World::new(10, 10, "test", 1);
        let data = bsk_data::GameData::default();
        let me = ObjectData { object_type: 0x30e, status: status(BOW, STAFF) };
        w.apply_update(&Update { tiles: List16(vec![]), new_objs: List16(vec![me]), drops: List16(vec![]) }, &data, 0);
        w
    }

    #[test]
    fn an_earlier_swaps_tick_leaves_the_weapon_in_hand() {
        let (mut w, mut swaps) = (world(), Swaps::default());
        swap(&mut w, &mut swaps, 0);
        assert_eq!(weapon(&w), STAFF);
        swap(&mut w, &mut swaps, 50);
        assert_eq!(weapon(&w), BOW);
        // the first swap's answer and tick, the second swap still on its way to the server
        swaps.answered();
        swaps.apply_new_tick(&mut w, &tick(STAFF, BOW), 120);
        assert_eq!(weapon(&w), BOW);
        swaps.answered();
        swaps.apply_new_tick(&mut w, &tick(BOW, STAFF), 220);
        assert_eq!(weapon(&w), BOW);
    }

    #[test]
    fn a_refused_swap_is_put_back() {
        let (mut w, mut swaps) = (world(), Swaps::default());
        swap(&mut w, &mut swaps, 0);
        swaps.answered();
        swaps.apply_new_tick(&mut w, &tick(BOW, STAFF), 100);
        assert_eq!(weapon(&w), BOW);
    }

    #[test]
    fn a_swap_never_answered_is_forgotten() {
        let (mut w, mut swaps) = (world(), Swaps::default());
        swap(&mut w, &mut swaps, 0);
        swaps.apply_new_tick(&mut w, &tick(BOW, STAFF), FORGET_AFTER + 1);
        assert_eq!(weapon(&w), BOW);
    }
}
