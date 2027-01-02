using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;

namespace Ridge
{
    public partial class Run
    {
        // The worker must not enumerate live collections or read changing positions.
        // Cue and Timber records are immutable once emitted. Their lists are not.
        internal Run SnapshotCopy()
        {
            var copy = (Run)MemberwiseClone();
            copy.players = players.ConvertAll(h => {
                var p = h.PresentationCopy();
                p.bag = CopyBag(h.bag);
                p.CopyJournal(h);
                return p;
            });
            copy.structures = structures.ConvertAll(b => {
                var p = b.Copy();
                if (b.box != null) p.box = CopyBag(b.box);
                return p;
            });
            copy.animals = animals.ConvertAll(a => a.Copy());
            copy.traveller = traveller?.Copy();
            copy.cables = new List<ZipCable>(cables);
            copy.ambushes = new List<Ambush>(ambushes);
            copy.workOrders=new Dictionary<int,float>(workOrders);
            copy.spent = new Dictionary<int,int>(spent);
            copy.sounds = new List<Cue>(sounds);
            copy.timber = new List<Timber>(timber);
            copy.drops = drops.ConvertAll(d => d.Copy());
            copy.tracks = tracks.ConvertAll(t => t.Copy());
            copy.arrows = arrows.ConvertAll(a => a.Copy());
            copy.shards = shards.ConvertAll(a => a.Copy());
            return copy;
        }
        static Bag CopyBag(Bag bag) => new Bag { unlimited=bag.unlimited, qty = (int[])bag.qty.Clone() };
    }

    // Bound work to one encoding and one waiting snapshot across all seats.
    // Reliable join, voice and button messages never enter this queue.
    internal sealed class SnapshotSender
    {
        sealed class Job
        {
            internal Frame frame;
            internal Link[] recipients;
        }
        readonly object gate = new object();
        Job latest;
        bool running;
        public void Offer(Frame frame, Link[] recipients)
        {
            if (recipients.Length == 0) return;
            frame.run = frame.run.SnapshotCopy();
            // Initial join carries the immutable site survey. Avoid sending it
            // again twenty times a second with ordinary movement snapshots.
            frame.run.survey=null;
            lock (gate)
            {
                latest = new Job { frame=frame, recipients=recipients };
                if (running) return;
                running = true;
                ThreadPool.QueueUserWorkItem(Encode);
            }
        }
        void Encode(object unused)
        {
            while (true)
            {
                Job work;
                lock (gate)
                {
                    work=latest;
                    latest=null;
                    if (work==null) { running=false; return; }
                }
                try
                {
                    byte[] data=Codec.Packet(work.frame);
                    foreach(var peer in work.recipients) peer.Snapshot(data);
                }
                catch (Exception)
                {
                    // End only these connections if their world cannot be encoded.
                    foreach(var peer in work.recipients) peer.Dispose();
                }
            }
        }
    }
}
