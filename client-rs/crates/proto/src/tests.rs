//! Byte-exact tests against layouts written out by hand from the server's C# code.

use super::*;

/// Big-endian byte builder for expected frames.
#[derive(Default)]
struct B(Vec<u8>);

impl B {
    fn u8(mut self, v: u8) -> Self {
        self.0.push(v);
        self
    }
    fn u16(mut self, v: u16) -> Self {
        self.0.extend(v.to_be_bytes());
        self
    }
    fn i16(mut self, v: i16) -> Self {
        self.0.extend(v.to_be_bytes());
        self
    }
    fn i32(mut self, v: i32) -> Self {
        self.0.extend(v.to_be_bytes());
        self
    }
    fn i64(mut self, v: i64) -> Self {
        self.0.extend(v.to_be_bytes());
        self
    }
    fn f32(mut self, v: f32) -> Self {
        self.0.extend(v.to_be_bytes());
        self
    }
    fn utf(mut self, s: &str) -> Self {
        self.0.extend((s.len() as u16).to_be_bytes());
        self.0.extend(s.as_bytes());
        self
    }
    fn frame(self, id: u8) -> Vec<u8> {
        let mut out = ((self.0.len() + 5) as u32).to_be_bytes().to_vec();
        out.push(id);
        out.extend(self.0);
        out
    }
}

#[test]
fn hello_matches_hello_handler() {
    let msg = ClientMessage::Hello(Hello {
        build_version: "1.0".into(),
        game_id: -2,
        guid: "abc".into(),
        password: "pw".into(),
        key_time: -1,
        key: vec![9, 8].into(),
        map_json: LongString("{}".into()),
    });
    let expected = B::default()
        .utf("1.0")
        .i32(-2)
        .utf("abc")
        .utf("pw")
        .i32(-1)
        .i16(2)
        .u8(9)
        .u8(8)
        .i32(2)
        .u8(b'{')
        .u8(b'}')
        .frame(16);
    assert_eq!(msg.to_frame(), expected);
}

#[test]
fn move_matches_move_handler() {
    let msg = ClientMessage::Move(Move {
        tick_id: 7,
        time: 1000,
        new_position: WorldPos { x: 1.5, y: 2.5 },
        records: vec![MoveRecord { time: 990, x: 1.0, y: 2.0 }].into(),
    });
    let expected = B::default().i32(7).i32(1000).f32(1.5).f32(2.5).i16(1).i32(990).f32(1.0).f32(2.0).frame(4);
    assert_eq!(msg.to_frame(), expected);
}

#[test]
fn update_ack_is_an_empty_body() {
    assert_eq!(ClientMessage::UpdateAck(UpdateAck {}).to_frame(), vec![0, 0, 0, 5, 10]);
}

#[test]
fn update_with_string_and_int_stats() {
    let body = B::default()
        .i16(1)
        .i16(3)
        .i16(4)
        .i32(0x1234) // tile
        .i16(1)
        .i32(0x030e) // object type
        .i32(77) // object id
        .f32(10.5)
        .f32(20.5)
        .i16(5)
        .u8(31) // name: a string
        .utf("Tester")
        .u8(0) // max hp: an int
        .i32(700)
        .u8(122) // first item data slot: a string
        .utf("{}")
        .u8(stat::LIFETIME_MS) // new countdown stats are integers
        .i32(2_000)
        .u8(stat::condition_duration(1))
        .i32(500)
        .i16(1)
        .i32(99) // drop
        .0;
    let msg = ServerMessage::decode(9, &body).unwrap();
    let ServerMessage::Update(u) = &msg else { panic!("not an Update") };
    assert_eq!(u.tiles[0], GroundTile { x: 3, y: 4, tile_type: 0x1234 });
    let obj = &u.new_objs[0];
    assert_eq!(obj.object_type, 0x030e);
    assert_eq!(obj.status.object_id, 77);
    assert_eq!(obj.status.pos, WorldPos { x: 10.5, y: 20.5 });
    assert_eq!(obj.status.stats[0], StatData { id: 31, value: StatValue::Str("Tester".into()) });
    assert_eq!(obj.status.stats[1], StatData { id: 0, value: StatValue::Int(700) });
    assert_eq!(obj.status.stats[2], StatData { id: 122, value: StatValue::Str("{}".into()) });
    assert_eq!(obj.status.stats[3], StatData { id: stat::LIFETIME_MS, value: StatValue::Int(2_000) });
    assert_eq!(obj.status.stats[4], StatData { id: stat::condition_duration(1), value: StatValue::Int(500) });
    assert_eq!(*u.drops, vec![99]);
    // And back to the same bytes.
    let mut w = wire::Writer::default();
    msg.encode_body(&mut w);
    assert_eq!(w.buf, body);
}

#[test]
fn map_info_matches_server() {
    let body = B::default()
        .i16(256)
        .i16(128)
        .utf("Nexus")
        .utf("{nexus}")
        .i32(-559038737) // seed 0xDEADBEEF
        .u8(1)
        .u8(2)
        .u8(1)
        .u8(0)
        .utf("Nexus")
        .u8(0)
        .u8(1)
        .0;
    let ServerMessage::MapInfo(m) = ServerMessage::decode(23, &body).unwrap() else { panic!() };
    assert_eq!((m.width, m.height), (256, 128));
    assert_eq!(m.display_name, "{nexus}");
    assert_eq!(m.seed, 0xDEADBEEF);
    assert!(m.allow_player_teleport && !m.show_displays && m.disable_abilities && !m.disable_shooting);
}

#[test]
fn enemy_shoot_spread_is_optional() {
    let short = B::default().i32(1).i32(2).u8(3).f32(4.0).f32(5.0).f32(0.5).i32(60);
    let ServerMessage::EnemyShoot(e) = ServerMessage::decode(51, &short.0).unwrap() else { panic!() };
    assert_eq!(e.spread, None);
    let full = B::default().i32(1).i32(2).u8(3).f32(4.0).f32(5.0).f32(0.5).i32(60).u8(5).f32(0.25);
    let ServerMessage::EnemyShoot(e) = ServerMessage::decode(51, &full.0).unwrap() else { panic!() };
    assert_eq!(e.spread, Some(ShotSpread { num_shots: 5, angle_inc: 0.25 }));
    assert_eq!(e.starting_pos, WorldPos { x: 4.0, y: 5.0 });
}

#[test]
fn quest_damage_full_assists_are_optional() {
    // QuestDamageFull.Write: id, type, max hp, dead, the hitters (name, class, damage), ours
    let old = B::default().i32(7).i16(0x0d5a).i32(9000).u8(1).u8(1).utf("Dpsone").i16(797).i32(8000).i32(8000);
    let ServerMessage::QuestDamageFull(d) = ServerMessage::decode(92, &old.0).unwrap() else { panic!() };
    assert_eq!((d.assists, d.mine_assist), (None, None));
    // then the assists (name, class, assist credit) and ours
    let new = old.u8(1).utf("Healerone").i16(784).i32(1800).i32(1800);
    let ServerMessage::QuestDamageFull(d) = ServerMessage::decode(92, &new.0).unwrap() else { panic!() };
    assert_eq!(d.mine, 8000);
    let a = d.assists.unwrap();
    assert_eq!((a[0].name.as_str(), a[0].class, a[0].damage), ("Healerone", 784, 1800));
    assert_eq!(d.mine_assist, Some(1800));
}

#[test]
fn server_player_shoot_bullet_type_is_optional() {
    let short = B::default().i32(1).i32(2).i32(3).f32(4.0).f32(5.0).f32(0.5).i32(60);
    let ServerMessage::ServerPlayerShoot(s) = ServerMessage::decode(7, &short.0).unwrap() else { panic!() };
    assert_eq!(s.bullet_type, None);
    let full = B::default().i32(1).i32(2).i32(3).f32(4.0).f32(5.0).f32(0.5).i32(60).u8(2);
    let ServerMessage::ServerPlayerShoot(s) = ServerMessage::decode(7, &full.0).unwrap() else { panic!() };
    assert_eq!((s.bullet_type, s.damage, s.container_type), (Some(2), 60, 3));
}

#[test]
fn damage_has_a_byte_counted_effect_list() {
    let body = B::default().i32(5).u8(2).u8(3).u8(9).i32(120).u8(1).i32(4).i32(6).u8(0).0;
    let ServerMessage::Damage(d) = ServerMessage::decode(8, &body).unwrap() else { panic!() };
    assert_eq!(*d.effects, vec![3, 9]);
    assert_eq!((d.damage_amount, d.kill, d.bullet_id, d.object_id, d.pierce), (120, true, 4, 6, false));
}

#[test]
fn truncated_message_is_an_error() {
    let body = B::default().i32(1).0;
    assert!(ServerMessage::decode(1, &body).is_err());
}

#[test]
fn unknown_ids_are_kept() {
    let msg = ServerMessage::decode(200, &[1, 2, 3]).unwrap();
    assert_eq!(msg, ServerMessage::Unknown { id: 200, body: vec![1, 2, 3] });
    assert_eq!(msg.to_frame(), vec![0, 0, 0, 8, 200, 1, 2, 3]);
}

#[test]
fn frames_split_across_reads() {
    let a = ServerMessage::Ping(Ping { serial: 1, round_trip_time: 2 }).to_frame();
    let b = ServerMessage::QuestObjId(QuestObjId { object_id: 3 }).to_frame();
    let stream: Vec<u8> = a.iter().chain(&b).copied().collect();
    for split in 0..stream.len() {
        let mut dec = FrameDecoder::default();
        let mut got = Vec::new();
        for chunk in [&stream[..split], &stream[split..]] {
            dec.push(chunk);
            while let Some((id, body)) = dec.next_frame().unwrap() {
                got.push(ServerMessage::decode(id, body).unwrap());
            }
        }
        assert_eq!(got.len(), 2, "split at {split}");
        assert_eq!(got[1], ServerMessage::QuestObjId(QuestObjId { object_id: 3 }));
    }
}

#[test]
fn bad_frame_length_is_an_error() {
    let mut dec = FrameDecoder::default();
    dec.push(&[0, 0, 0, 2, 1]);
    assert!(dec.next_frame().is_err());
}

#[test]
fn every_client_message_round_trips() {
    let msgs: Vec<ClientMessage> = vec![
        Create { class_type: 782, skin_type: 0, flags: 1 }.into(),
        PlayerShoot { time: 1, bullet_id: 2, container_type: 3, starting_pos: WorldPos { x: 1.0, y: 2.0 }, angle: 0.5 }
            .into(),
        InvSwap {
            time: 1,
            position: WorldPos::default(),
            slot_object1: SlotObject { object_id: 1, slot_id: 4, object_type: -1 },
            slot_object2: SlotObject { object_id: 2, slot_id: 5, object_type: 0xa00 },
        }
        .into(),
        AcceptTrade { my_offer: vec![true, false].into(), your_offer: vec![false].into() }.into(),
        MarketAdd { slots: vec![4, 5].into(), price: 100, currency: 0, hours: 24 }.into(),
        PlayerText { text: "héllo /tell".into() }.into(),
        ViewRadius { radius: 22 }.into(),
        Forge { result: 0x497a, slots: vec![4, 13].into() }.into(),
        ForgeSell { slots: vec![6].into() }.into(),
        Height { z: 4.5 }.into(),
    ];
    for msg in msgs {
        let frame = msg.to_frame();
        let back = ClientMessage::decode(frame[4], &frame[5..]).unwrap();
        assert_eq!(back, msg);
    }
}

#[test]
fn forge_messages_match_forge_handlers() {
    // ForgeData.Write: a short count of recipes (result, fame, advanced, a byte count of
    // ingredients), then a short count of prices (item, fame).
    let body = B::default().i16(1).i16(0x0a0f).i32(500).u8(1).u8(2).i16(0x0a01).i16(0x0a02).i16(1).i16(0x0a01).i32(30).0;
    let ServerMessage::ForgeData(d) = ServerMessage::decode(96, &body).unwrap() else { panic!() };
    assert_eq!((d.recipes[0].result, d.recipes[0].fame, d.recipes[0].advanced), (0x0a0f, 500, true));
    assert_eq!(*d.recipes[0].items, vec![0x0a01, 0x0a02]);
    assert_eq!((d.prices[0].item, d.prices[0].fame), (0x0a01, 30));
    // ForgeResult.Write: sold, success, item, fame, message.
    let body = B::default().u8(0).u8(1).i16(0x0a0f).i32(250).utf("").0;
    let ServerMessage::ForgeResult(r) = ServerMessage::decode(99, &body).unwrap() else { panic!() };
    assert_eq!((r.sold, r.success, r.item, r.fame), (false, true, 0x0a0f, 250));
    // ForgeHandler reads the result, then a byte count of slots.
    let frame = ClientMessage::from(Forge { result: 0x0a0f, slots: vec![4, 5].into() }).to_frame();
    assert_eq!(frame, B::default().i16(0x0a0f).u8(2).u8(4).u8(5).frame(97));
    // ForgeShards.Write: a short count of shards (item, count); ForgeWithdrawHandler reads the item.
    let body = B::default().i16(1).i16(0x5844).i32(7).0;
    let ServerMessage::ForgeShards(s) = ServerMessage::decode(100, &body).unwrap() else { panic!() };
    assert_eq!((s.shards[0].item, s.shards[0].count), (0x5844, 7));
    let frame = ClientMessage::from(ForgeWithdraw { item: 0x5844 }).to_frame();
    assert_eq!(frame, B::default().i16(0x5844).frame(101));
    // ForgeVaultItems.Write: a short count of items (item, count).
    let body = B::default().i16(1).i16(0x0a01).i32(3).0;
    let ServerMessage::ForgeVault(v) = ServerMessage::decode(102, &body).unwrap() else { panic!() };
    assert_eq!((v.items[0].item, v.items[0].count), (0x0a01, 3));
}

#[test]
fn the_key_and_pet_storage_matches_its_handler() {
    // KeyPets.Write: ok, message, each half (holds, fame, gold), then the short-counted copies
    // (item, data); KeyPetsHandler reads the action, the item, where and the price.
    let body = B::default().u8(1).utf("ok").i32(2).i32(500).i32(100).i32(7).i32(1000).i32(100).i16(2).i16(0x0a01).utf("").i16(0x0a02).utf("{}").0;
    let ServerMessage::KeyPets(k) = ServerMessage::decode(190, &body).unwrap() else { panic!() };
    assert_eq!((k.ok, k.message.as_str(), k.keys.holds, k.keys.fame, k.pets.holds, k.pets.fame, k.pets.gold), (true, "ok", 2, 500, 7, 1000, 100));
    assert_eq!((k.items.len(), k.items[1].item, k.items[1].data.as_str()), (2, 0x0a02, "{}"));
    assert_eq!(ClientMessage::from(KeyPetsAct { action: 4, item: 0x0a01, at: 1, price: 500 }).to_frame(), B::default().u8(4).i16(0x0a01).i16(1).i32(500).frame(189));
}

#[test]
fn collection_and_pet_pen_match_their_handlers() {
    // CollectionContents.Write: short-counted types (all, have), then short-counted groups (name,
    // icon, level, short-counted items).
    let body = B::default().i16(2).i16(0x0a01).i16(0x0a02).i16(1).i16(0x0a02).i16(1).utf("Lost Halls").i16(0x0712).u8(5).i16(1).i16(0x0a01).0;
    let ServerMessage::Collection(c) = ServerMessage::decode(137, &body).unwrap() else { panic!() };
    assert_eq!((c.all.len(), c.have[0], c.groups[0].name.as_str(), c.groups[0].icon, c.groups[0].level, c.groups[0].items[0]),
        (2, 0x0a02, "Lost Halls", 0x0712, 5, 0x0a01));
    assert_eq!(ClientMessage::from(CollectionRequest {}).to_frame(), B::default().frame(136));
    // PetPenData.Write: pet, base size, size, shards, needed, ok, message; PetPenActHandler reads
    // the action and the slot.
    let body = B::default().i16(0x1234).u8(1).u8(2).i32(300).u8(25).u8(1).utf("ok").0;
    let ServerMessage::PetPen(p) = ServerMessage::decode(139, &body).unwrap() else { panic!() };
    assert_eq!((p.pet, p.base_size, p.size, p.shards, p.shards_needed, p.ok, p.message.as_str()), (0x1234, 1, 2, 300, 25, true, "ok"));
    assert!(p.level.is_none());
    // from 2.6.4 its level follows: level, last, food, food at its level and the next, damage a
    // second now and at its last, HP (now, last, ms) and MP (now, last, ms)
    let body = B::default().i16(0x1234).u8(1).u8(1).i32(0).u8(25).u8(1).utf("").u8(3).u8(15).i32(130).i32(115).i32(270)
        .i32(90).i32(180).i16(12).i16(19).i16(2000).i16(5).i16(8).i16(3000).u8(2).i32(5000).i32(350).0;
    let ServerMessage::PetPen(p) = ServerMessage::decode(139, &body).unwrap() else { panic!() };
    let l = p.level.unwrap();
    assert_eq!((l.level, l.max_level, l.xp, l.xp_level, l.xp_next, l.dps, l.dps_max), (3, 15, 130, 115, 270, 90, 180));
    assert_eq!((l.hp, l.hp_max, l.hp_ms, l.mp, l.mp_max, l.mp_ms), (12, 19, 2000, 5, 8, 3000));
    assert_eq!((l.pen_size, l.pen_fame, l.pen_gold), (2, 5000, 350));
    assert!(p.grow.is_none());
    // from 2.6.5 growing the pet follows: its size as grown, the fame and the gold
    let body = [body, B::default().u8(1).i32(3000).i32(200).0].concat();
    let ServerMessage::PetPen(p) = ServerMessage::decode(139, &body).unwrap() else { panic!() };
    let g = p.grow.unwrap();
    assert_eq!((g.pet_size, g.fame, g.gold), (1, 3000, 200));
    assert_eq!(ClientMessage::from(PetPenAct { action: 2, slot: 5, slots: Rest::default() }).to_frame(), B::default().u8(2).u8(5).frame(138));
    // 15 feeds several slots: their count, then each slot
    assert_eq!(ClientMessage::from(PetPenAct { action: 15, slot: 3, slots: Rest(vec![4, 9, 12]) }).to_frame(), B::default().u8(15).u8(3).u8(4).u8(9).u8(12).frame(138));
    // NexusPlacesMessage.Write: a short count of places (name, kind, x, y, icon).
    let body = B::default().i16(1).utf("Divine Forge").u8(0).f32(164.5).f32(94.5).i16(0x497a).0;
    let ServerMessage::NexusPlaces(n) = ServerMessage::decode(141, &body).unwrap() else { panic!() };
    assert_eq!((n.places[0].name.as_str(), n.places[0].kind, n.places[0].x, n.places[0].y, n.places[0].icon), ("Divine Forge", 0, 164.5, 94.5, 0x497a));
    assert_eq!(ClientMessage::from(NexusPlacesRequest {}).to_frame(), B::default().frame(140));
}

#[test]
fn imprint_messages_match_imprint_handlers() {
    // ImprintHandler reads the inventory slot, then the imprint's id, then any stats picked;
    // ImprintRequestHandler nothing.
    let frame = ClientMessage::from(Imprint { slot: 4, imprint: 43, raised: 2, lowered: 4, lowered2: 7 }).to_frame();
    assert_eq!(frame, B::default().u8(4).u8(43).u8(2).u8(4).u8(7).frame(110));
    assert_eq!(ClientMessage::from(ImprintRequest {}).to_frame(), B::default().frame(109));
    // ImprintResult.Write: success, slot, message.
    let body = B::default().u8(0).u8(5).utf("No shard.").0;
    let ServerMessage::ImprintResult(r) = ServerMessage::decode(111, &body).unwrap() else { panic!() };
    assert_eq!((r.success, r.slot, r.message.as_str()), (false, 5, "No shard."));
    // ImprintVault.Write: a short count of items (chest, slot, item, three imprints);
    // ImprintVaultHandler reads the chest, the slot and the imprint.
    let body = B::default().i16(1).i16(3).u8(7).i16(0x5857).u8(1).u8(0).u8(22).0;
    let ServerMessage::ImprintVault(v) = ServerMessage::decode(112, &body).unwrap() else { panic!() };
    let g = &v.items[0];
    assert_eq!((g.chest, g.slot, g.item, g.offensive, g.defensive, g.misc), (3, 7, 0x5857, 1, 0, 22));
    let frame = ClientMessage::from(ImprintVaultApply { chest: 3, slot: 7, imprint: 11 }).to_frame();
    assert_eq!(frame, B::default().i16(3).u8(7).u8(11).frame(113));
}

#[test]
fn vault_messages_match_vault_contents_handler() {
    // VaultContentsHandler reads nothing; VaultContents.Write: a short count of chests (id, x,
    // y, gift), then a short count of items (chest, slot, item, three imprints).
    assert_eq!(ClientMessage::from(VaultContentsRequest {}).to_frame(), B::default().frame(114));
    let body = B::default().i16(2).i32(77).f32(10.5).f32(4.5).u8(0).i32(-1).f32(-1.0).f32(-1.0).u8(1).i16(1).i16(1).u8(6).i16(0x0a01).u8(0).u8(0).u8(0).0;
    let ServerMessage::VaultContents(v) = ServerMessage::decode(115, &body).unwrap() else { panic!() };
    assert_eq!((v.chests.len(), v.chests[0].id, v.chests[0].x, v.chests[0].y, v.chests[1].id), (2, 77, 10.5, 4.5, -1));
    assert_eq!((v.chests[0].gift, v.chests[1].gift), (false, true));
    let g = &v.items[0];
    assert_eq!((g.chest, g.slot, g.item), (1, 6, 0x0a01));
    assert!(v.hard.is_none() && v.seals.is_none());
    // a newer server: each chest's section, then the seals (chest, slot, class, level, fame, alive)
    let mut body = body;
    body.extend(B::default().i16(2).u8(1).u8(0).i16(1).i16(0).u8(3).i16(0x030e).i32(20).i32(1234).u8(1).0);
    let ServerMessage::VaultContents(v) = ServerMessage::decode(115, &body).unwrap() else { panic!() };
    assert_eq!(v.hard.unwrap().0, [true, false]);
    let s = &v.seals.unwrap().0[0];
    assert_eq!((s.chest, s.slot, s.class, s.level, s.fame, s.alive), (0, 3, 0x030e, 20, 1234, true));
    assert!(v.own.is_none());
    // a newer one still: whether each seal is our character's own
    body.extend(B::default().i16(1).u8(1).0);
    let ServerMessage::VaultContents(v) = ServerMessage::decode(115, &body).unwrap() else { panic!() };
    assert_eq!(v.own.unwrap().0, [true]);
    assert_eq!(ClientMessage::from(VaultChestMove { chest: 2, hard: true }).to_frame(), B::default().i16(2).u8(1).frame(186));
}

#[test]
fn marketplace_messages_match_market_handlers() {
    // MarketBrowseHandler reads an int and, when present, capability bytes for gold and tax totals;
    // MarketSellHandler a bool, an int, a byte, two ints and, when there, the currency (0 gold);
    // MarketActHandler a byte and two ints.
    assert_eq!(ClientMessage::from(MarketBrowse { version: -1, gold: None, tax_totals: None, deals: None }).to_frame(), B::default().i32(-1).frame(121));
    assert_eq!(ClientMessage::from(MarketBrowse { version: -1, gold: Some(1), tax_totals: None, deals: None }).to_frame(), B::default().i32(-1).u8(1).frame(121));
    assert_eq!(ClientMessage::from(MarketBrowse { version: -1, gold: Some(1), tax_totals: Some(1), deals: None }).to_frame(), B::default().i32(-1).u8(1).u8(1).frame(121));
    assert_eq!(ClientMessage::from(MarketBrowse { version: -1, gold: Some(1), tax_totals: Some(1), deals: Some(1) }).to_frame(), B::default().i32(-1).u8(1).u8(1).u8(1).frame(121));
    let sell = MarketSell { from_vault: true, chest: 2, slot: 5, price: 1500, hours: 72, currency: None, auction: None, buyout: None, offers: None };
    assert_eq!(ClientMessage::from(sell).to_frame(), B::default().u8(1).i32(2).u8(5).i32(1500).i32(72).frame(123));
    let sell = MarketSell { from_vault: true, chest: 2, slot: 5, price: 1500, hours: 72, currency: Some(0), auction: None, buyout: None, offers: None };
    assert_eq!(ClientMessage::from(sell).to_frame(), B::default().u8(1).i32(2).u8(5).i32(1500).i32(72).u8(0).frame(123));
    // MarketSellHandler then reads the auction byte, the buy-now price and whether it takes offers
    let sell = MarketSell { from_vault: false, chest: 0, slot: 4, price: 100, hours: 24, currency: Some(1), auction: Some(1), buyout: Some(900), offers: Some(0) };
    assert_eq!(ClientMessage::from(sell).to_frame(), B::default().u8(0).i32(0).u8(4).i32(100).i32(24).u8(1).u8(1).i32(900).u8(0).frame(123));
    // MarketDealHandler: a byte, two ints, a byte, a short, an int and a byte
    let deal = MarketDeal { action: 5, id: 0x0a01, amount: 250, slot: 0, qty: 3, hours: 72, currency: 0 };
    assert_eq!(ClientMessage::from(deal).to_frame(), B::default().u8(5).i32(0x0a01).i32(250).u8(0).i16(3).i32(72).u8(0).frame(178));
    // MarketPrices.Write: the item, then each sale's price, currency, time and whether it ended unsold
    let body = B::default().i16(0x0a01).i16(2).i32(500).u8(1).i32(100).u8(0).i32(7).u8(0).i32(90).u8(1).0;
    let ServerMessage::MarketPrices(p) = ServerMessage::decode(179, &body).unwrap() else { panic!() };
    assert_eq!((p.item_type, p.sales.len(), p.sales[0].price, p.sales[1].currency, p.sales[1].time), (0x0a01, 2, 500, 0, 90));
    assert_eq!((p.sales[0].expired, p.sales[1].expired), (0, 1));
    // MarketBids.Write: the listing, then each bid's bidder, amount and time
    let body = B::default().i32(42).i16(2).utf("Meapy").i32(300).i32(90).utf("Tester").i32(200).i32(80).0;
    let ServerMessage::MarketBids(b) = ServerMessage::decode(180, &body).unwrap() else { panic!() };
    assert_eq!((b.listing, b.bids.len(), b.bids[0].bidder.as_str(), b.bids[0].amount, b.bids[1].time), (42, 2, "Meapy", 300, 80));
    assert_eq!(ClientMessage::from(MarketAct { action: 1, id: 42, price: 900 }).to_frame(), B::default().u8(1).i32(42).i32(900).frame(124));
    // MarketListings.Write: version, now, unchanged, tax, limit; listings (id, item, price,
    // seller, start, end, stack, imprints); box (id, item, stack, imprints, why, time); history
    // (kind, item, price, net, other, time).
    let body = B::default().i32(7).i32(1_800_000_000).u8(0).u8(5).u8(10)
        .i16(1).i32(42).i16(0x0a01).i32(900).utf("Meapy").i32(100).i32(200).i16(0).u8(3).u8(0).u8(1)
        .i16(1).i32(9).i16(0x0a02).i16(4).u8(0).u8(0).u8(0).u8(1).i32(300)
        .i16(1).u8(2).i16(0x0a03).i32(100).i32(95).utf("Tester").i32(400).0;
    let ServerMessage::MarketListings(m) = ServerMessage::decode(122, &body).unwrap() else { panic!() };
    assert_eq!((m.version, m.now, m.unchanged, m.tax, m.limit), (7, 1_800_000_000, false, 5, 10));
    let l = &m.listings[0];
    assert_eq!((l.id, l.item_type, l.price, l.seller.as_str(), l.start, l.end, l.offensive, l.misc), (42, 0x0a01, 900, "Meapy", 100, 200, 3, 1));
    let b = &m.boxed[0];
    assert_eq!((b.box_id, b.item_type, b.stack, b.why, b.time), (9, 0x0a02, 4, 1, 300));
    let h = &m.history[0];
    assert_eq!((h.kind, h.item_type, h.price, h.net, h.other.as_str(), h.time), (2, 0x0a03, 100, 95, "Tester", 400));
    // an older server stops there; a newer one sends the next listing slot's price last
    assert_eq!(m.slot_price, None);
    let mut newer = body;
    newer.extend_from_slice(&1500i32.to_be_bytes());
    let ServerMessage::MarketListings(m) = ServerMessage::decode(122, &newer).unwrap() else { panic!() };
    assert_eq!((m.slot_price, m.gold_tax), (Some(1500), None));
    // to a client that knows gold: the gold tax, then each listing's and history line's currency
    // (0 gold, 1 fame), in order, and the cumulative tax totals.
    newer.extend_from_slice(&B::default().u8(10).i16(1).u8(0).i16(1).u8(1).0);
    let ServerMessage::MarketListings(m) = ServerMessage::decode(122, &newer).unwrap() else { panic!() };
    assert_eq!(m.gold_tax, Some(10));
    assert_eq!((m.listing_currencies.unwrap().0, m.history_currencies.unwrap().0), (vec![0], vec![1]));
    assert_eq!((m.fame_tax_removed, m.gold_tax_removed), (None, None));
    newer.extend_from_slice(&B::default().i64(3_000_000_000).i64(900_000_000_000).0);
    let ServerMessage::MarketListings(m) = ServerMessage::decode(122, &newer).unwrap() else {
        panic!()
    };
    assert_eq!(
        (m.fame_tax_removed, m.gold_tax_removed),
        (Some(3_000_000_000), Some(900_000_000_000))
    );
    assert_eq!(m.max_offers, None);
    // to a client that knows the deals: the limits; each listing's auction; the orders; the
    // prices; our offers; the offers on our listings
    newer.extend_from_slice(&B::default().u8(10).u8(10).u8(20).u8(5)
        .i16(1).u8(1).i32(900).i32(150).utf("Bidder").i16(2).u8(0)
        .i16(1).i32(77).i16(0x0a02).i32(300).u8(0).i16(5).i16(1).utf("Wanter").i32(999)
        .i16(1).i16(0x0a01).u8(1).i32(1200).u8(4).i32(1300).i32(50)
        .i16(1).i32(80).i32(42).i32(150).i32(60)
        .i16(1).i32(81).i32(43).utf("Offerer").i32(70).i32(61).0);
    let ServerMessage::MarketListings(m) = ServerMessage::decode(122, &newer).unwrap() else { panic!() };
    assert_eq!((m.max_offers, m.max_orders, m.max_order_qty, m.bid_step), (Some(10), Some(10), Some(20), Some(5)));
    let a = &m.auctions.as_ref().unwrap()[0];
    assert_eq!((a.auction, a.buyout, a.top_bid, a.top_bidder.as_str(), a.bids, a.offers), (true, 900, 150, "Bidder", 2, false));
    let o = &m.orders.as_ref().unwrap()[0];
    assert_eq!((o.id, o.item_type, o.price, o.currency, o.qty, o.filled, o.buyer.as_str(), o.end), (77, 0x0a02, 300, 0, 5, 1, "Wanter", 999));
    let p = &m.prices.as_ref().unwrap()[0];
    assert_eq!((p.item_type, p.currency, p.average, p.count, p.last, p.last_time), (0x0a01, 1, 1200, 4, 1300, 50));
    let mine = &m.my_offers.as_ref().unwrap()[0];
    assert_eq!((mine.id, mine.listing, mine.amount, mine.time), (80, 42, 150, 60));
    let tome = &m.offers_to_me.as_ref().unwrap()[0];
    assert_eq!((tome.id, tome.listing, tome.bidder.as_str(), tome.amount, tome.time), (81, 43, "Offerer", 70, 61));
    // then the Shiny items' data, and the tax on each of our listings
    assert_eq!(m.my_taxes, None);
    newer.extend_from_slice(&B::default().i16(0).i16(0).i16(1).i32(42).u8(50).0);
    let ServerMessage::MarketListings(m) = ServerMessage::decode(122, &newer).unwrap() else { panic!() };
    let t = &m.my_taxes.as_ref().unwrap()[0];
    assert_eq!((t.id, t.tax), (42, 50));
    assert_eq!(ClientMessage::from(MarketAct { action: 4, id: 0, price: 1500 }).to_frame(), B::default().u8(4).i32(0).i32(1500).frame(124));
    let body = B::default().u8(1).utf("Bought").i32(1234).0;
    let ServerMessage::MarketResult(r) = ServerMessage::decode(125, &body).unwrap() else { panic!() };
    assert_eq!((r.ok, r.message.as_str(), r.fame, r.gold), (true, "Bought", 1234, None));
    let body = B::default().u8(1).utf("Bought").i32(1234).i32(56).0;
    let ServerMessage::MarketResult(r) = ServerMessage::decode(125, &body).unwrap() else { panic!() };
    assert_eq!(r.gold, Some(56));
}

#[test]
fn quest_messages_match_quest_handlers() {
    // QuestsData.Write: now, rank, points, colour rank, ranks (name, points, colour), periods
    // (period, resets, swaps left, bonus claimed, bonus), quests (period, id, title, text,
    // progress, goal, claimed, rewards), the login track (day, ready, streak, total, next, days
    // (milestone, rewards)), achievements (id, category, title, text, claimed, progress, goals,
    // next points, next rewards). A reward is kind, item, amount.
    let reward = |b: B, kind: u8, item: i16, amount: i32| b.u8(kind).i16(item).i32(amount);
    let mut b = B::default().i32(1_800_000_000).u8(1).i32(120).u8(255);
    b = b.u8(1).utf("Adventurer").i32(100).i32(0xCD8A4E);
    b = b.u8(1).u8(0).i32(1_800_003_600).u8(1).u8(0).u8(1);
    b = reward(b, 1, 0x0c69, 1);
    b = b.u8(1).u8(0).utf("d_gods").utf("Godslayer's Errand").utf("Defeat 40 gods.").i32(12).i32(40).u8(0).u8(1);
    b = reward(b, 0, 0, 150);
    b = b.u8(3).u8(1).i32(4).i32(9).i32(1_800_003_600).u8(1).u8(1).u8(1);
    b = reward(b, 0, 0, 50);
    b = b.u8(1).utf("oryx").utf("Combat").utf("Oryx's Bane").utf("Help defeat Oryx 10 times.").u8(1).i32(3).u8(2).i32(1).i32(10).i32(20).u8(1);
    b = reward(b, 0, 0, 100);
    let ServerMessage::QuestsData(d) = ServerMessage::decode(104, &b.0).unwrap() else { panic!() };
    assert_eq!((d.gifts.as_ref(), d.looks), (None, None));
    // then the gifts (none here) and the Customize window's choices: champion colour, champion
    // glow, legend, own glow, name from, glow from
    let b = b.u8(0).i32(0xFFD24A).i32(0).u8(1).i32(0).u8(1).u8(2);
    let ServerMessage::QuestsData(d) = ServerMessage::decode(104, &b.0).unwrap() else { panic!() };
    let looks = d.looks.unwrap();
    assert_eq!((looks.champion_color, looks.champion_glow, looks.legend, looks.own_glow, looks.name_from, looks.glow_from), (0xFFD24A, 0, true, 0, 1, 2));
    assert_eq!(d.arena_first, None);
    // then whether the account came first in an ended Arena season
    let b = b.u8(1);
    let ServerMessage::QuestsData(d) = ServerMessage::decode(104, &b.0).unwrap() else { panic!() };
    assert_eq!(d.arena_first, Some(true));
    assert_eq!(d.arena_glows, None);
    // then every ended season's glow: season, colour, held
    let b = b.u8(2).u8(1).i32(0xFF69B4).u8(1).u8(2).i32(0x40F0FF).u8(0);
    let ServerMessage::QuestsData(d) = ServerMessage::decode(104, &b.0).unwrap() else { panic!() };
    let glows = d.arena_glows.as_ref().unwrap();
    assert_eq!((glows.len(), glows[1].season, glows[1].color, glows[1].held, glows[0].held), (2, 2, 0x40F0FF, false, true));
    assert_eq!(d.first_steps, None);
    // then the First Steps (id, title, text, goal, rewards), the one we're at, its progress, and
    // whether the rewards wait
    let b = b.u8(1).utf("gear").utf("Gear up").utf("Type /gear").i32(1).u8(1).u8(0).u16(0).i32(50).u8(0).i32(7).u8(1);
    let ServerMessage::QuestsData(d) = ServerMessage::decode(104, &b.0).unwrap() else { panic!() };
    let step = &d.first_steps.as_ref().unwrap()[0];
    assert_eq!((step.id.as_str(), step.title.as_str(), step.goal, step.rewards[0].amount), ("gear", "Gear up", 1, 50));
    assert_eq!((d.first_step_at, d.first_step_progress, d.first_steps_held), (Some(0), Some(7), Some(true)));
    assert_eq!((d.hard, d.hard_quests.as_ref()), (None, None));
    // then whether we play a Hard Mode character, and for each quest what it did itself, whether
    // it's its own, and the class of another that could claim it
    let b = b.u8(1).u8(1).i32(9).u8(1).u16(0x030e);
    let ServerMessage::QuestsData(d) = ServerMessage::decode(104, &b.0).unwrap() else { panic!() };
    assert_eq!((d.hard, d.hard_quests.as_ref().unwrap()[0]), (Some(true), HardQuest { own: 9, ours: true, other: 0x030e }));
    assert_eq!((d.now, d.rank, d.points, d.color_rank), (1_800_000_000, 1, 120, 255));
    assert_eq!((d.ranks[0].name.as_str(), d.ranks[0].color), ("Adventurer", 0xCD8A4E));
    assert_eq!((d.periods[0].rerolls_left, d.periods[0].bonus[0].item), (1, 0x0c69));
    assert_eq!((d.quests[0].id.as_str(), d.quests[0].progress, d.quests[0].goal, d.quests[0].rewards[0].amount), ("d_gods", 12, 40, 150));
    assert_eq!((d.login_day, d.login_ready, d.login_streak, d.login_total), (3, true, 4, 9));
    assert!(d.login_days[0].milestone);
    assert_eq!((d.achievements[0].claimed, d.achievements[0].progress, &*d.achievements[0].goals), (1, 3, &vec![1, 10]));
    assert_eq!(d.achievements[0].next_points, 20);
    // QuestResult, QuestNoticeMessage, QuestProgress (a short count of kind, index, progress).
    let ServerMessage::QuestResult(r) = ServerMessage::decode(106, &B::default().u8(1).utf("Done!").0).unwrap() else { panic!() };
    assert!(r.success && r.message == "Done!");
    let ServerMessage::QuestNotice(n) = ServerMessage::decode(107, &B::default().u8(1).utf("Achievement earned!").utf("x").0).unwrap() else { panic!() };
    assert_eq!((n.kind, n.title.as_str()), (1, "Achievement earned!"));
    let ServerMessage::QuestProgress(p) = ServerMessage::decode(108, &B::default().i16(1).u8(1).i16(5).i32(77).0).unwrap() else { panic!() };
    assert_eq!((p.changes[0].kind, p.changes[0].index, p.changes[0].progress), (1, 5, 77));
    // QuestClaimHandler reads a byte, then a string; QuestsRequest is empty.
    let frame = ClientMessage::from(QuestClaim { kind: 3, id: "oryx".into() }).to_frame();
    assert_eq!(frame, B::default().u8(3).utf("oryx").frame(105));
    assert_eq!(ClientMessage::from(QuestsRequest {}).to_frame(), B::default().frame(103));
}

#[test]
fn arena_vote_messages_match_arena_votes() {
    // ArenaVoteHandler reads a byte.
    assert_eq!(ClientMessage::from(ArenaVote { action: 5 }).to_frame(), B::default().u8(5).frame(119));
    // ArenaVotes.Write: open, next wave, max combine, combine, next needed, combine needed,
    // starting, a byte count of voters (object id, name, next, pick).
    let body = B::default().u8(1).i32(7).u8(5).u8(2).u8(2).u8(2).u8(0).u8(1).i32(1001).utf("Tester").u8(1).u8(2).0;
    let ServerMessage::ArenaVotes(v) = ServerMessage::decode(120, &body).unwrap() else { panic!() };
    assert_eq!((v.open, v.next_wave, v.max_combine, v.combine, v.next_needed, v.combine_needed, v.starting), (true, 7, 5, 2, 2, 2, false));
    let p = &v.voters[0];
    assert_eq!((p.object_id, p.name.as_str(), p.next, p.pick), (1001, "Tester", true, 2));
}

#[test]
fn arena_round_matches_arena_round_message() {
    // ArenaRoundMessage.Write: kind, season, first and last wave, a byte count of rounds (wave,
    // title, format, twist, a byte count of boss types).
    let body = B::default().u8(1).u8(2).i32(12).i32(13).u8(2)
        .i32(12).utf("The Snake Pit").u8(3).u8(1).u8(2).u16(0x0d4f).u16(0x0d50)
        .i32(13).utf("Candyland").u8(0).u8(0).u8(0).0;
    let ServerMessage::ArenaRound(r) = ServerMessage::decode(170, &body).unwrap() else { panic!() };
    assert_eq!((r.kind, r.season, r.wave, r.last_wave, r.rounds.len()), (1, 2, 12, 13, 2));
    let first = &r.rounds[0];
    assert_eq!((first.wave, first.title.as_str(), first.format, first.twist), (12, "The Snake Pit", 3, 1));
    assert_eq!(first.bosses.iter().copied().collect::<Vec<_>>(), vec![0x0d4f, 0x0d50]);
    assert!(r.rounds[1].bosses.is_empty());
}

#[test]
fn crucible_matches_crucible_message() {
    // CrucibleMessage.Write: kind, floor, cue, champion type, seconds, text.
    let body = B::default().u8(3).u8(2).u8(6).u16(0xc650).i32(95).utf("Rising Tide").0;
    let ServerMessage::Crucible(c) = ServerMessage::decode(175, &body).unwrap() else { panic!() };
    assert_eq!((c.kind, c.floor, c.cue, c.champion, c.seconds, c.text.as_str()), (3, 2, 6, 0xc650, 95, "Rising Tide"));
}

#[test]
fn pass_messages_match_pass_tracker() {
    // PassActHandler reads the kind, then the value.
    assert_eq!(ClientMessage::from(PassAct { kind: 1, value: -1 }).to_frame(), B::default().u8(1).i32(-1).frame(171));
    // PassRewardInfo.Write: kind, item, amount, name.
    let reward = |b: B, kind: u8, item: u16, amount: i32, name: &str| b.u8(kind).u16(item).i32(amount).utf(name);
    // PassDataMessage.Write
    let mut b = B::default().i32(1_000).u8(1).utf("frostfall").utf("Frostfall").utf("frost")
        .i32(0x8FD0FF).i32(0x12233F).i32(0xEAF7FF).i32(10).i32(20)
        .i32(2_500).i32(1_000).i32(1_500).i32(1_000).i32(1_234).u8(1)
        .u8(50).u8(3).u8(1).i32(0)
        .u8(1);
    b = reward(b.u8(1), 0, 0, 100, "");
    b = reward(b.u8(2), 4, 0xE100, 0x030e, "Frostcrown Archmage");
    b = reward(b, 3, 0, 100, "");
    b = b.u8(1).u8(0);
    b = reward(b.u8(1), 1, 0x0a1f, 2, "");
    b = b.u8(2).u8(0).i32(150).u8(13).i32(5).i32(15);
    b = b.u8(1).u8(2).utf("Frostcrown").i32(0x8FD0FF).u8(1).u8(2);
    b = b.u8(0).u8(0).utf("Emberwake").utf("ember").i32(30).u8(1).u8(1);
    let ServerMessage::PassData(d) = ServerMessage::decode(172, &b.0).unwrap() else { panic!() };
    assert!(d.active && d.gilded && d.first_dungeon_ready);
    assert_eq!((d.season_name.as_str(), d.xp, d.momentum, d.pace_tier, d.gold), ("Frostfall", 2_500, 50, 3, 1_234));
    assert_eq!(d.tiers.len(), 1);
    assert_eq!((d.tiers[0].free.len(), d.tiers[0].gilded.len(), d.tiers[0].free_claimed), (1, 2, true));
    assert_eq!((d.tiers[0].gilded[0].kind, d.tiers[0].gilded[0].item, d.tiers[0].gilded[0].name.as_str()), (4, 0xE100, "Frostcrown Archmage"));
    assert_eq!((d.cache[0].item, d.sources.len(), d.sources[1].amount, d.dungeon_step), (0x0a1f, 2, 5, 15));
    assert_eq!((d.auras[0].name.as_str(), d.auras[0].owned, d.aura, d.colors.len()), ("Frostcrown", true, 2, 0));
    assert_eq!((d.next_name.as_str(), d.next_starts_at, d.community_luck, d.community_rolls), ("Emberwake", 30, 1, 1));
    // an older server stops there; a newer one says whether the Gilded chat title shows
    assert_eq!(d.show_title, None);
    let ServerMessage::PassData(d) = ServerMessage::decode(172, &B(b.0.clone()).u8(0).0).unwrap() else { panic!() };
    assert_eq!(d.show_title, Some(false));
    assert!(d.pet_effects.is_none());
    // and from 2.6.6 the pet effects and the one worn
    let body = B(b.0).u8(1).u8(1).u8(4).utf("Phoenix Wings").i32(0xFF6A2A).u8(1).u8(4).0;
    let ServerMessage::PassData(d) = ServerMessage::decode(172, &body).unwrap() else { panic!() };
    let fx = d.pet_effects.unwrap();
    assert_eq!((fx[0].id, fx[0].name.as_str(), fx[0].owned, d.pet_effect), (4, "Phoenix Wings", true, Some(4)));
    assert!(d.opening.is_none() && d.next_prizes.is_none());
    // and from 2.7.6 the prizes, a season opening with how the last one went, and the next one's
    let more = reward(B(body).u8(1), 4, 0xE103, 0x0311, "Cinderblade Ronin").u8(1).utf("Frostfall").u8(47).u8(1);
    let more = reward(more.u8(1), 0, 0, 900, "").i32(0xC9B4FF).i32(0x130F33).i32(0xF1ECFF);
    let body = reward(more.u8(1), 1, 0xE2A3, 1, "").0;
    let ServerMessage::PassData(d) = ServerMessage::decode(172, &body).unwrap() else { panic!() };
    assert_eq!((d.prizes.unwrap()[0].item, d.opening, d.last_name.as_deref(), d.last_tier, d.last_gilded), (0xE103, Some(true), Some("Frostfall"), Some(47), Some(true)));
    assert_eq!((d.last_paid.unwrap()[0].amount, d.next_accent, d.next_light, d.next_prizes.unwrap()[0].item), (900, Some(0xC9B4FF), Some(0xF1ECFF), 0xE2A3));
    // PassXp.Write and PassResult.Write
    let ServerMessage::PassXp(x) = ServerMessage::decode(173, &B::default().i32(150).u8(0).i32(2_650).u8(2).u8(1).0).unwrap() else { panic!() };
    assert_eq!((x.gained, x.source, x.xp, x.tier, x.momentum), (150, 0, 2_650, 2, true));
    let body = reward(B::default().u8(3).u8(1).i32(1).utf("Opened!").u8(1), 3, 0, 50, "").0;
    let ServerMessage::PassResult(r) = ServerMessage::decode(174, &body).unwrap() else { panic!() };
    assert_eq!((r.code, r.success, r.count, r.rewards[0].amount), (3, true, 1, 50));
}

#[test]
fn visit_messages_match_visit_answer_handler() {
    // VisitAnswerHandler reads the id, then the answer.
    assert_eq!(ClientMessage::from(VisitAnswer { id: 7, answer: 1 }).to_frame(), B::default().i32(7).u8(1).frame(126));
    // VisitRequest.Write: id, name, world, seconds.
    let body = B::default().i32(7).utf("Tester").utf("Snake Pit").u8(30).0;
    let ServerMessage::VisitRequest(v) = ServerMessage::decode(127, &body).unwrap() else { panic!() };
    assert_eq!((v.id, v.name.as_str(), v.world.as_str(), v.seconds, v.summon), (7, "Tester", "Snake Pit", 30, None));
    // ... then, for a client that sent VisitAnswer 254, whether it's a summon.
    let body = B::default().i32(8).utf("Tester").utf("Snake Pit").u8(30).u8(1).0;
    let ServerMessage::VisitRequest(v) = ServerMessage::decode(127, &body).unwrap() else { panic!() };
    assert_eq!(v.summon, Some(true));
}

#[test]
fn realm_event_messages_match_realm_events() {
    // RealmEventsSubscribeHandler reads nothing; QuestPickHandler the object id.
    assert_eq!(ClientMessage::from(RealmEventsSubscribe {}).to_frame(), B::default().frame(116));
    assert_eq!(ClientMessage::from(QuestPick { object_id: 1234 }).to_frame(), B::default().i32(1234).frame(118));
    // RealmEvents.Write: defeated, needed, picked, a byte count of entries (kind, object id, type,
    // name, x, y), then the hundredths of the next event (a newer server's).
    let body = B::default().i32(3).i32(13).i32(77).u8(1).u8(1).i32(77).i16(0xb030u16 as i16).utf("Lost Sentry").f32(512.5).f32(300.0).0;
    let ServerMessage::RealmEvents(r) = ServerMessage::decode(117, &body).unwrap() else { panic!() };
    assert_eq!((r.defeated, r.needed, r.picked, r.part), (3, 13, 77, None));
    let newer = [&body[..], &[45]].concat();
    let ServerMessage::RealmEvents(n) = ServerMessage::decode(117, &newer).unwrap() else { panic!() };
    assert_eq!(n.part, Some(45));
    let e = &r.entries[0];
    assert_eq!((e.kind, e.object_id, e.object_type, e.name.as_str(), e.x, e.y), (1, 77, 0xb030, "Lost Sentry", 512.5, 300.0));
}

#[test]
fn track_messages_match_track_messages() {
    // TrackHandler: act, kind, id
    assert_eq!(ClientMessage::from(Track { action: 1, kind: 2, id: 0xb030 }).to_frame(), B::default().u8(1).u8(2).i16(0xb030u16 as i16).frame(191));
    // TrackList.Write: in a realm, the lands, the dungeons, the monsters with their lands and drops
    let body = B::default()
        .u8(1)
        .u8(1).utf("the Tidepools").i16(0x0d61).f32(300.0).f32(200.0).u8(1).u8(4)
        .u8(1).i16(0x0717).utf("Beachzone")
        .i16(1).i16(0x0d61).u8(2).u8(3).i16(4).i16(120).u8(1).u8(0).u8(1).i16(0x0717).i16(300)
        .0;
    let ServerMessage::TrackList(l) = ServerMessage::decode(192, &body).unwrap() else { panic!() };
    assert!(l.in_realm);
    assert_eq!((l.lands[0].name.as_str(), l.lands[0].event_type, l.lands[0].x, l.lands[0].event, l.lands[0].wait), ("the Tidepools", 0x0d61, 300.0, 1, 4));
    assert_eq!((l.dungeons[0].portal, l.dungeons[0].name.as_str()), (0x0717, "Beachzone"));
    let m = &l.sources[0];
    assert_eq!((m.object_type, m.kind, m.state, m.count, m.distance), (0x0d61, 2, 3, 4, 120));
    assert_eq!((m.lands[0], m.portals[0].portal, m.portals[0].chance), (0, 0x0717, 300));
    // TrackState.Write
    let body = B::default().u8(1).u8(1).i16(0x0717).i16(0x0d61).i32(77).f32(12.5).f32(-1.0).u8(255).i16(300).u8(2).i32(9).0;
    let ServerMessage::TrackState(t) = ServerMessage::decode(193, &body).unwrap() else { panic!() };
    assert_eq!((t.status, t.kind, t.id, t.source, t.object_id, t.x, t.y), (1, 1, 0x0717, 0x0d61, 77, 12.5, -1.0));
    assert_eq!((t.land, t.chance, t.wait, t.waystone), (255, 300, 2, 9));
    let ServerMessage::LandHere(h) = ServerMessage::decode(194, &[3]).unwrap() else { panic!() };
    assert_eq!(h.land, 3);
}

#[test]
fn community_messages_match_community_goals() {
    // CommunityRequestHandler reads nothing; CommunityClaimHandler the key, then the tier.
    assert_eq!(ClientMessage::from(CommunityRequest {}).to_frame(), B::default().frame(128));
    assert_eq!(ClientMessage::from(CommunityClaim { key: "oryx@20261019".into(), tier: 255 }).to_frame(), B::default().utf("oryx@20261019").u8(255).frame(130));
    // CommunityDataMessage.Write: now, week end, a byte count of tier names, the Overdrive name, a
    // byte count of rarities, then a byte count of goals: key, title, text, icon, special,
    // starts, ends, running, goal, goal as written, total, participants, minimum, mine, rank, a
    // byte count of tiers (at, claimed, rewards), the same of Overdrive levels, a byte count of
    // loot (item, count, rarity, chance, best), the top's size, whether claimed, its rewards, and
    // a byte count of contributors (name, amount).
    let body = B::default()
        .i32(1_800_000_000).i32(1_800_300_000)
        .u8(2).utf("Spark").utf("Flame")
        .utf("Overdrive").u8(2).utf("common").utf("rare")
        .u8(1)
        .utf("oryx@20261019").utf("Down with the Mad God").utf("Defeat Oryx.").i16(0x0932).u8(0).i32(10).i32(20).u8(1)
        .i32(20).i32(15).i32(9).i32(4).i32(1).i32(5).i32(2)
        .u8(2).i32(4).u8(1).u8(1).u8(0).i16(0).i32(200).i32(8).u8(0).u8(0)
        .u8(1).i32(25).u8(0).u8(1).u8(2).i16(0).i32(1)
        .u8(1).i16(0x0b2c).u8(3).u8(1).i16(250).i16(900)
        .u8(3).u8(0).u8(1).u8(1).i16(0x0a1b).i32(1)
        .u8(1).utf("Tester").i32(7)
        .0;
    let ServerMessage::CommunityData(d) = ServerMessage::decode(129, &body).unwrap() else { panic!() };
    assert_eq!((d.now, d.week_ends_at, &*d.tier_names), (1_800_000_000, 1_800_300_000, &vec!["Spark".to_owned(), "Flame".to_owned()]));
    assert_eq!((d.bonus_name.as_str(), d.rarities.len()), ("Overdrive", 2));
    let g = &d.goals[0];
    assert_eq!((g.key.as_str(), g.icon, g.special, g.running), ("oryx@20261019", 0x0932, false, true));
    assert_eq!((g.goal, g.base_goal, g.total, g.participants, g.minimum, g.mine, g.rank), (20, 15, 9, 4, 1, 5, 2));
    assert_eq!((g.bonus[0].at, g.bonus[0].claimed, g.bonus[0].rewards[0].kind, g.bonus[0].rewards[0].amount), (25, false, 2, 1));
    assert_eq!((g.loot[0].item, g.loot[0].count, g.loot[0].rarity, g.loot[0].chance, g.loot[0].best), (0x0b2c, 3, 1, 250, 900));
    assert_eq!((g.tiers[0].at, g.tiers[0].claimed, g.tiers[0].rewards[0].amount), (4, true, 200));
    assert_eq!((g.tiers[1].at, g.tiers[1].claimed, g.tiers[1].rewards.len()), (8, false, 0));
    assert_eq!((g.top_count, g.top_claimed, g.top_rewards[0].item), (3, false, 0x0a1b));
    assert_eq!((g.top[0].name.as_str(), g.top[0].amount), ("Tester", 7));
    // CommunityNotice.Write: kind, title, text.
    let ServerMessage::CommunityNotice(n) = ServerMessage::decode(131, &B::default().u8(2).utf("Flame reached!").utf("x").0).unwrap() else { panic!() };
    assert_eq!((n.kind, n.title.as_str(), n.rolls.is_none()), (2, "Flame reached!", true));
    // a claim paid, with its loot rolls: item, count, rarity, stop, then the reel's (item, rarity)
    let body = B::default().u8(0).utf("Claimed!").utf("x").u8(1).i16(0x0b2c).u8(2).u8(4).u8(1).u8(2).i16(0x0a1b).u8(0).i16(0x0b2c).u8(4).0;
    let ServerMessage::CommunityNotice(n) = ServerMessage::decode(131, &body).unwrap() else { panic!() };
    let r = &n.rolls.as_ref().unwrap()[0];
    assert_eq!((r.item, r.count, r.rarity, r.stop, r.reel.len()), (0x0b2c, 2, 4, 1, 2));
    assert_eq!((r.reel[0].item, r.reel[0].rarity, r.reel[1].item), (0x0a1b, 0, 0x0b2c));
}

#[test]
fn rally_and_guide_match_server() {
    // CommunityBoostHandler reads the run's key; GuideSubscribeHandler a bool.
    assert_eq!(ClientMessage::from(CommunityBoost { key: "oryx@20261019".into() }).to_frame(), B::default().utf("oryx@20261019").frame(175));
    assert_eq!(ClientMessage::from(GuideSubscribe { on: true }).to_frame(), B::default().u8(1).frame(176));
    // CommunityDataMessage.Write after its goals: whether we can rally, the rally's minutes and
    // multiplier, then a byte count of rallies (key, ends, who, whether ours, how many).
    let body = B::default()
        .i32(1_800_000_000).i32(1_800_300_000).u8(0).utf("Overdrive").u8(0).u8(0)
        .u8(1).u8(30).u8(2)
        .u8(1).utf("oryx@20261019").i32(1_800_001_800).utf("Tester").u8(1).u8(3)
        .0;
    let ServerMessage::CommunityData(d) = ServerMessage::decode(129, &body).unwrap() else { panic!() };
    assert_eq!((d.can_rally, d.rally_minutes, d.rally_multiplier), (Some(true), Some(30), Some(2)));
    let r = &d.rallies.as_ref().unwrap()[0];
    assert_eq!((r.key.as_str(), r.ends_at, r.by.as_str(), r.mine, r.count), ("oryx@20261019", 1_800_001_800, "Tester", true, 3));
    // a 2.7.2 server stops there; a newer one says whether the week's rally is spent
    assert_eq!(d.rally_spent, None);
    let mut spent = body;
    spent.push(1);
    let ServerMessage::CommunityData(d) = ServerMessage::decode(129, &spent).unwrap() else { panic!() };
    assert_eq!((d.rally_spent, d.hard), (Some(true), None));
    // then whether we play a Hard Mode character, and its own part of each goal: how much, and
    // whether that places
    let hard = B(spent).u8(1).u8(1).i32(40).u8(1).0;
    let ServerMessage::CommunityData(d) = ServerMessage::decode(129, &hard).unwrap() else { panic!() };
    assert_eq!((d.hard, d.hard_shares.as_ref().unwrap()[0]), (Some(true), HardShare { own: 40, top: true }));
    // a server before the rally stops after the goals
    let old = B::default().i32(1_800_000_000).i32(1_800_300_000).u8(0).utf("Overdrive").u8(0).u8(0).0;
    let ServerMessage::CommunityData(d) = ServerMessage::decode(129, &old).unwrap() else { panic!() };
    assert_eq!((d.can_rally, d.rallies.is_none()), (None, true));
    // DungeonGuide.Write: the boss's type and place, the walk's length, a short count of tiles.
    let body = B::default().i16(0x0932).f32(80.5).f32(41.5).i32(52).i16(2).i16(10).i16(12).i16(14).i16(12).0;
    let ServerMessage::DungeonGuide(g) = ServerMessage::decode(177, &body).unwrap() else { panic!() };
    assert_eq!((g.object_type, g.x, g.y, g.length), (0x0932, 80.5, 41.5, 52));
    assert_eq!((g.points[0].x, g.points[0].y, g.points[1].x, g.points[1].y), (10, 12, 14, 12));
    let ServerMessage::DungeonGuide(none) = ServerMessage::decode(177, &B::default().i16(0).f32(0.0).f32(0.0).i32(0).i16(0).0).unwrap() else { panic!() };
    assert!(none.points.is_empty());
}

#[test]
fn new_players_guide_matches_server() {
    // GuideHelloHandler reads nothing; GuideMessages.cs writes the other two.
    assert_eq!(ClientMessage::from(GuideHello {}).to_frame(), B::default().frame(187));
    let line = B::default().i32(41).utf("level10.open").i32(10).utf("See the ducks?").0;
    let ServerMessage::GuideLine(l) = ServerMessage::decode(187, &line).unwrap() else { panic!() };
    assert_eq!((l.object_id, l.line.as_str(), l.n, l.text.as_str()), (41, "level10.open", 10, "See the ducks?"));
    let state = B::default().u8(1).i32(41).f32(80.5).f32(41.5).u8(1).u8(0).u8(1).0;
    let ServerMessage::GuideState(g) = ServerMessage::decode(188, &state).unwrap() else { panic!() };
    assert_eq!((g.who, g.object_id, g.x, g.y, g.news, g.off, g.on), (1, 41, 80.5, 41.5, true, false, true));
}

#[test]
fn layers_match_server() {
    // LayersMessage.Write: the floors' height, then each square of the floors above the map
    let body = B::default().f32(3.0).i16(1).u8(1).i16(6).i16(14).i16(0x9c05u16 as i16).0;
    let msg = ServerMessage::decode(132, &body).unwrap();
    let ServerMessage::Layers(l) = &msg else { panic!("expected ServerMessage::Layers") };
    assert_eq!(l.height, 3.0);
    assert_eq!(l.tiles[0], LayerTile { level: 1, x: 6, y: 14, tile_type: 0x9c05 });
    let mut w = wire::Writer::default();
    msg.encode_body(&mut w);
    assert_eq!(w.buf, body);
}

#[test]
fn floor_tiles_match_server() {
    // FloorTilesMessage.Write: each square changed, as LayersMessage's
    let body = B::default().i16(2).u8(2).i16(70).i16(88).i16(0x8e12u16 as i16).u8(0).i16(5).i16(6).i16(0xff).0;
    let msg = ServerMessage::decode(183, &body).unwrap();
    let ServerMessage::FloorTiles(f) = &msg else { panic!("expected ServerMessage::FloorTiles") };
    assert_eq!(f.tiles[0], LayerTile { level: 2, x: 70, y: 88, tile_type: 0x8e12 });
    assert_eq!(f.tiles[1], LayerTile { level: 0, x: 5, y: 6, tile_type: 0xff });
    let mut w = wire::Writer::default();
    msg.encode_body(&mut w);
    assert_eq!(w.buf, body);
}

#[test]
fn ping_messages_match_ping_handler() {
    // PingMarkHandler reads the kind, the position, the height and the object marked.
    let frame = ClientMessage::from(PingMark { kind: 1, x: 10.5, y: 20.25, z: 0.0, target_id: 99 }).to_frame();
    assert_eq!(frame, B::default().u8(1).f32(10.5).f32(20.25).f32(0.0).i32(99).frame(134));
    // PingShow.Write: player, name, kind, x, y, z, target, relation.
    let body = B::default().i32(1001).utf("Tester").u8(3).f32(1.5).f32(2.5).f32(3.0).i32(0).u8(2).0;
    let msg = ServerMessage::decode(135, &body).unwrap();
    let ServerMessage::PingShow(p) = &msg else { panic!("expected ServerMessage::PingShow") };
    assert_eq!((p.player_id, p.name.as_str(), p.kind, p.x, p.y, p.z, p.target_id, p.relation), (1001, "Tester", 3, 1.5, 2.5, 3.0, 0, 2));
    let mut w = wire::Writer::default();
    msg.encode_body(&mut w);
    assert_eq!(w.buf, body);
}

#[test]
fn spectate_messages_match_the_scrying_glass() {
    // SpectateInfo.Write: serial, target, name, world, map, size, background, object type.
    let body = B::default().i16(7).i32(1234).utf("Meapy").utf("Realm").utf("Realm of the Mad God").i16(2048).u8(0).i16(0x0300).0;
    let ServerMessage::SpectateInfo(i) = ServerMessage::decode(163, &body).unwrap() else { panic!() };
    assert_eq!((i.serial, i.target_id, i.name.as_str(), i.world.as_str(), i.size, i.object_type), (7, 1234, "Meapy", "Realm", 2048, 0x0300));
    // SpectateFeed.Write: the serial, the inner message's id, then its body as it is.
    let inner = B::default().i32(5).i32(100).i16(0).0;
    let body = B::default().i16(7).u8(12).0.into_iter().chain(inner.clone()).collect::<Vec<u8>>();
    let ServerMessage::SpectateFeed(f) = ServerMessage::decode(164, &body).unwrap() else { panic!() };
    assert_eq!((f.serial, f.kind, &f.body.0), (7, 12, &inner));
    let ServerMessage::NewTick(t) = ServerMessage::decode(f.kind, &f.body.0).unwrap() else { panic!() };
    assert_eq!((t.tick_id, t.tick_time), (5, 100));
    // SpectateStatus.Write: index, count, watchers, picked; SpectateChat.Write: kind, name,
    // stars, name colour, text.
    let ServerMessage::SpectateStatus(s) = ServerMessage::decode(165, &B::default().u8(2).u8(5).i16(3).u8(1).0).unwrap() else { panic!() };
    assert_eq!((s.index, s.count, s.watchers, s.picked), (2, 5, 3, true));
    let body = B::default().u8(0).utf("Tester").i32(12).i32(0xF52476).utf("nice dodge").0;
    let ServerMessage::SpectateChat(c) = ServerMessage::decode(166, &body).unwrap() else { panic!() };
    assert_eq!((c.kind, c.name.as_str(), c.stars, c.name_color, c.text.as_str()), (0, "Tester", 12, 0xF52476, "nice dodge"));
    // SpectateHandler reads a byte; SpectateSayHandler a string.
    assert_eq!(ClientMessage::from(Spectate { action: 3 }).to_frame(), B::default().u8(3).frame(162));
    assert_eq!(ClientMessage::from(SpectateSay { text: "hi".into() }).to_frame(), B::default().utf("hi").frame(167));
}

#[test]
fn grave() {
    // GraveHandler reads a byte; GraveInfo.Write an int.
    assert_eq!(ClientMessage::from(Grave { action: 255 }).to_frame(), B::default().u8(255).frame(168));
    let ServerMessage::GraveInfo(g) = ServerMessage::decode(169, &B::default().i32(600_000).0).unwrap() else { panic!() };
    assert_eq!(g.ms, 600_000);
}
